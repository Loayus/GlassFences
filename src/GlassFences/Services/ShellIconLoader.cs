using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Loads the real Explorer image of files on a dedicated STA thread: a thumbnail for pictures and documents
/// that have one, the system icon otherwise. Results are frozen and delivered on the UI dispatcher.
/// </summary>
internal sealed class ShellIconLoader : IIconLoader, IDisposable
{
    private const int SiigbfResizeToFit = 0x0;
    private const int SiigbfIconOnly = 0x4;

    private readonly BlockingCollection<IconRequest> _requests = new();
    private readonly Dispatcher _dispatcher;
    private readonly Thread _thread;

    public ShellIconLoader(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _thread = new Thread(ProcessRequests) { IsBackground = true, Name = "GlassFences icon loader" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    /// <summary>Queues the loading of the image of <paramref name="path"/> at <paramref name="pixelSize"/> pixels.</summary>
    public void Request(string path, int pixelSize, Action<ImageSource?> onLoaded)
    {
        if (!_requests.IsAddingCompleted)
        {
            _requests.Add(new IconRequest(path, Math.Clamp(pixelSize, 16, 512), onLoaded));
        }
    }

    public void Dispose()
    {
        _requests.CompleteAdding();
        _thread.Join(TimeSpan.FromSeconds(1));
    }

    private void ProcessRequests()
    {
        foreach (var request in _requests.GetConsumingEnumerable())
        {
            ImageSource? image = null;
            try
            {
                image = LoadImage(request.Path, request.PixelSize);
            }
            catch (Exception exception) when (exception is COMException or ArgumentException or InvalidCastException)
            {
                ErrorLog.Write($"Loading icon of '{request.Path}'", exception);
            }

            _dispatcher.BeginInvoke(DispatcherPriority.Background, request.OnLoaded, image);
        }
    }

    private static ImageSource? LoadImage(string path, int pixelSize)
    {
        if (Shell32.SHCreateItemFromParsingName(path, 0, ShellIids.ShellItemImageFactory, out object item) != 0)
        {
            return null;
        }

        try
        {
            var factory = (IShellItemImageFactory)item;
            var size = new NativeSize { Width = pixelSize, Height = pixelSize };
            if (factory.GetImage(size, SiigbfResizeToFit, out nint bitmap) != 0
                && factory.GetImage(size, SiigbfIconOnly, out bitmap) != 0)
            {
                return null;
            }

            try
            {
                return ToBitmapSource(bitmap);
            }
            finally
            {
                Gdi32.DeleteObject(bitmap);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(item);
        }
    }

    /// <summary>Copies a 32-bit HBITMAP into a frozen WPF bitmap, keeping its alpha channel.</summary>
    private static BitmapSource? ToBitmapSource(nint bitmap)
    {
        if (Gdi32.GetObject(bitmap, Marshal.SizeOf<NativeBitmap>(), out var info) == 0 || info.Width <= 0 || info.Height <= 0)
        {
            return null;
        }

        int width = info.Width;
        int height = info.Height;
        var header = new BitmapInfoHeader
        {
            Size = 40,
            Width = width,
            Height = -height, // Negative height asks for a top-down DIB.
            Planes = 1,
            BitCount = 32,
        };
        byte[] pixels = new byte[width * height * 4];

        nint hdc = Gdi32.CreateCompatibleDC(0);
        try
        {
            if (Gdi32.GetDIBits(hdc, bitmap, 0, (uint)height, pixels, ref header, Gdi32.DibRgbColors) == 0)
            {
                return null;
            }
        }
        finally
        {
            Gdi32.DeleteDC(hdc);
        }

        // Thumbnails of opaque pictures come without any alpha: make them opaque instead of invisible.
        bool hasAlpha = false;
        for (int index = 3; index < pixels.Length; index += 4)
        {
            if (pixels[index] != 0)
            {
                hasAlpha = true;
                break;
            }
        }

        if (!hasAlpha)
        {
            for (int index = 3; index < pixels.Length; index += 4)
            {
                pixels[index] = 255;
            }
        }

        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
        source.Freeze();
        return source;
    }

    private sealed record IconRequest(string Path, int PixelSize, Action<ImageSource?> OnLoaded);
}
