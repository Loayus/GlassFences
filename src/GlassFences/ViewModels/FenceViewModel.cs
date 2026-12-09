using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.ViewModels;

/// <summary>
/// State of one fence: its title and the live content of the folder it is a portal to.
/// </summary>
internal sealed partial class FenceViewModel : ObservableObject, IDisposable
{
    /// <summary>Above this count the remaining items are not displayed, to keep the fence responsive.</summary>
    public const int MaxItems = 500;

    /// <summary>Room around an icon in its grid cell, for its label, in device independent pixels.</summary>
    public const double ItemPadding = 36;

    private const double DefaultIconSize = 48;
    private static readonly TimeSpan MissingFolderPollInterval = TimeSpan.FromSeconds(3);

    private readonly IIconLoader _iconLoader;
    private readonly Dispatcher _dispatcher;
    private FolderWatcher? _watcher;
    private DispatcherTimer? _missingFolderTimer;
    private FenceItemViewModel? _selectionAnchor;
    private int _reloadGeneration;
    private double _dpiScale = 1.0;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaceholderMessage))]
    private bool _isFolderMissing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlaceholderMessage))]
    private bool _isEmpty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HiddenItemsMessage))]
    private int _hiddenItemCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ItemWidth))]
    private double _iconSize = DefaultIconSize;

    /// <summary>True while files that can be dropped are dragged over the fence.</summary>
    [ObservableProperty]
    private bool _isDropTarget;

    public FenceViewModel(FenceConfig config, IIconLoader iconLoader)
    {
        Config = config;
        _iconLoader = iconLoader;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _title = config.Title;
    }

    public FenceConfig Config { get; }

    public Guid Id => Config.Id;

    public string FolderPath => Config.FolderPath;

    public ObservableCollection<FenceItemViewModel> Items { get; } = new();

    /// <summary>Width of one cell of the icon grid, in device independent pixels.</summary>
    public double ItemWidth => IconSize + ItemPadding;

    /// <summary>Message shown in place of the items when the folder is empty or missing.</summary>
    public string PlaceholderMessage => IsFolderMissing
        ? $"Dossier introuvable\n{FolderPath}"
        : IsEmpty ? "Dossier vide\nGlissez des fichiers ici" : string.Empty;

    /// <summary>Note shown under the items when the folder holds more than <see cref="MaxItems"/> entries.</summary>
    public string HiddenItemsMessage => HiddenItemCount > 0 ? $"… et {HiddenItemCount} autres éléments" : string.Empty;

    public IReadOnlyList<FenceItemViewModel> SelectedItems => Items.Where(item => item.IsSelected).ToList();

    /// <summary>Starts watching the folder and loads its content.</summary>
    public void Start()
    {
        StartWatching();
        Reload();
    }

    /// <summary>Points the fence to another folder.</summary>
    public void ChangeFolder(string folderPath)
    {
        Config.FolderPath = folderPath;
        _missingFolderTimer?.Stop();
        Items.Clear();
        OnPropertyChanged(nameof(FolderPath));
        OnPropertyChanged(nameof(PlaceholderMessage));
        Start();
    }

    /// <summary>Updates the DPI used to request icons at the right pixel size.</summary>
    public void SetDpiScale(double dpiScale)
    {
        if (Math.Abs(dpiScale - _dpiScale) < 0.01)
        {
            return;
        }

        _dpiScale = dpiScale;
        foreach (var item in Items)
        {
            LoadIcon(item);
        }
    }

    /// <summary>Re-reads the folder content in the background, then merges it into <see cref="Items"/>.</summary>
    public async void Reload()
    {
        int generation = ++_reloadGeneration;
        string folderPath = FolderPath;
        List<FolderEntry>? entries;
        try
        {
            entries = await Task.Run(() => FolderEnumerator.Enumerate(folderPath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            entries = null;
        }

        // A more recent reload (or a folder change) superseded this one.
        if (generation == _reloadGeneration)
        {
            ApplyEntries(entries);
        }
    }

    /// <summary>Merges a fresh listing into <see cref="Items"/>, keeping existing items (and their icons) when possible.</summary>
    /// <param name="entries">The sorted folder content, or null when the folder does not exist.</param>
    public void ApplyEntries(IReadOnlyList<FolderEntry>? entries)
    {
        if (entries is null)
        {
            IsFolderMissing = true;
            HiddenItemCount = 0;
            Items.Clear();
            IsEmpty = false;
            StartMissingFolderPolling();
            return;
        }

        IsFolderMissing = false;
        HiddenItemCount = Math.Max(0, entries.Count - MaxItems);

        var existing = Items.ToDictionary(item => item.FullPath, StringComparer.OrdinalIgnoreCase);
        var target = new List<FenceItemViewModel>(Math.Min(entries.Count, MaxItems));
        foreach (var entry in entries.Take(MaxItems))
        {
            if (existing.TryGetValue(entry.FullPath, out var item))
            {
                if (item.Update(entry))
                {
                    LoadIcon(item);
                }
            }
            else
            {
                item = new FenceItemViewModel(entry);
                LoadIcon(item);
            }

            target.Add(item);
        }

        SynchronizeItems(target);
        if (_selectionAnchor is not null && !Items.Contains(_selectionAnchor))
        {
            _selectionAnchor = null;
        }

        IsEmpty = Items.Count == 0;
    }

    /// <summary>Selects only <paramref name="item"/>.</summary>
    public void SelectOnly(FenceItemViewModel item)
    {
        foreach (var other in Items)
        {
            other.IsSelected = ReferenceEquals(other, item);
        }

        _selectionAnchor = item;
    }

    /// <summary>Adds or removes <paramref name="item"/> from the selection (Ctrl + click).</summary>
    public void ToggleSelection(FenceItemViewModel item)
    {
        item.IsSelected = !item.IsSelected;
        _selectionAnchor = item;
    }

    /// <summary>Selects every item between the last clicked item and <paramref name="item"/> (Shift + click).</summary>
    public void SelectRange(FenceItemViewModel item)
    {
        int anchorIndex = _selectionAnchor is null ? -1 : Items.IndexOf(_selectionAnchor);
        int itemIndex = Items.IndexOf(item);
        if (anchorIndex < 0 || itemIndex < 0)
        {
            SelectOnly(item);
            return;
        }

        int first = Math.Min(anchorIndex, itemIndex);
        int last = Math.Max(anchorIndex, itemIndex);
        for (int index = 0; index < Items.Count; index++)
        {
            Items[index].IsSelected = index >= first && index <= last;
        }
    }

    public void ClearSelection()
    {
        foreach (var item in Items)
        {
            item.IsSelected = false;
        }

        _selectionAnchor = null;
    }

    public void Dispose()
    {
        _reloadGeneration++;
        StopWatching();
        _missingFolderTimer?.Stop();
    }

    partial void OnTitleChanged(string value) => Config.Title = value;

    partial void OnIconSizeChanged(double value)
    {
        foreach (var item in Items)
        {
            LoadIcon(item);
        }
    }

    private void LoadIcon(FenceItemViewModel item)
    {
        int pixelSize = (int)Math.Round(IconSize * _dpiScale);
        _iconLoader.Request(item.FullPath, pixelSize, image =>
        {
            if (image is not null)
            {
                item.Icon = image;
            }
        });
    }

    private void SynchronizeItems(IReadOnlyList<FenceItemViewModel> target)
    {
        for (int index = 0; index < target.Count; index++)
        {
            var wanted = target[index];
            if (index < Items.Count && ReferenceEquals(Items[index], wanted))
            {
                continue;
            }

            int currentIndex = Items.IndexOf(wanted);
            if (currentIndex >= 0)
            {
                Items.Move(currentIndex, index);
            }
            else
            {
                Items.Insert(index, wanted);
            }
        }

        // Items that disappeared were pushed after the wanted ones.
        while (Items.Count > target.Count)
        {
            Items.RemoveAt(Items.Count - 1);
        }
    }

    private void StartWatching()
    {
        StopWatching();
        try
        {
            _watcher = new FolderWatcher(FolderPath, _dispatcher);
            _watcher.Changed += (_, _) => Reload();
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            // Missing folder: Reload() switches to the "folder missing" state and polls for its return.
            _watcher = null;
        }
    }

    private void StopWatching()
    {
        _watcher?.Dispose();
        _watcher = null;
    }

    private void StartMissingFolderPolling()
    {
        StopWatching();
        if (_missingFolderTimer is null)
        {
            _missingFolderTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher) { Interval = MissingFolderPollInterval };
            _missingFolderTimer.Tick += (_, _) =>
            {
                if (Directory.Exists(FolderPath))
                {
                    _missingFolderTimer.Stop();
                    Start();
                }
            };
        }

        _missingFolderTimer.Start();
    }
}
