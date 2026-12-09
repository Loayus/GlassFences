using System.Windows.Media;

namespace GlassFences.Services;

/// <summary>Asynchronous provider of file icons and thumbnails.</summary>
internal interface IIconLoader
{
    /// <summary>Queues the loading of the image of <paramref name="path"/>; <paramref name="onLoaded"/> runs on the UI thread.</summary>
    void Request(string path, int pixelSize, Action<ImageSource?> onLoaded);
}
