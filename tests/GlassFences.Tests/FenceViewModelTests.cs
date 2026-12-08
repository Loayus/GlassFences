using System.Windows.Media;
using GlassFences.Models;
using GlassFences.Services;
using GlassFences.ViewModels;

namespace GlassFences.Tests;

public sealed class FenceViewModelTests
{
    [Fact]
    public void ApplyEntries_KeepsExistingItemsAndFollowsNewOrder()
    {
        var viewModel = CreateViewModel();
        viewModel.ApplyEntries(new[] { Entry("a"), Entry("b"), Entry("c") });
        var itemB = viewModel.Items[1];

        viewModel.ApplyEntries(new[] { Entry("c"), Entry("b"), Entry("d") });

        Assert.Equal(new[] { "c", "b", "d" }, viewModel.Items.Select(item => item.DisplayName));
        Assert.Same(itemB, viewModel.Items[1]);
    }

    [Fact]
    public void ApplyEntries_ReloadsIconOnlyForNewOrModifiedFiles()
    {
        var iconLoader = new RecordingIconLoader();
        var viewModel = CreateViewModel(iconLoader);
        viewModel.ApplyEntries(new[] { Entry("a"), Entry("b") });
        iconLoader.RequestedPaths.Clear();

        viewModel.ApplyEntries(new[] { Entry("a"), Entry("b", size: 99), Entry("c") });

        Assert.Equal(new[] { PathOf("b"), PathOf("c") }, iconLoader.RequestedPaths);
    }

    [Fact]
    public void ApplyEntries_ReportsMissingFolderAndEmptyFolder()
    {
        var viewModel = CreateViewModel();

        viewModel.ApplyEntries(Array.Empty<FolderEntry>());
        Assert.True(viewModel.IsEmpty);
        Assert.False(viewModel.IsFolderMissing);

        viewModel.ApplyEntries(null);
        Assert.True(viewModel.IsFolderMissing);
        Assert.Contains("introuvable", viewModel.PlaceholderMessage);
    }

    [Fact]
    public void ApplyEntries_CapsTheNumberOfDisplayedItems()
    {
        var viewModel = CreateViewModel();

        viewModel.ApplyEntries(Enumerable.Range(0, FenceViewModel.MaxItems + 7).Select(index => Entry($"f{index:D4}")).ToList());

        Assert.Equal(FenceViewModel.MaxItems, viewModel.Items.Count);
        Assert.Equal(7, viewModel.HiddenItemCount);
    }

    [Fact]
    public void SelectRange_SelectsFromAnchorToItem()
    {
        var viewModel = CreateViewModel();
        viewModel.ApplyEntries(new[] { Entry("a"), Entry("b"), Entry("c"), Entry("d") });

        viewModel.SelectOnly(viewModel.Items[1]);
        viewModel.SelectRange(viewModel.Items[3]);

        Assert.Equal(new[] { "b", "c", "d" }, viewModel.SelectedItems.Select(item => item.DisplayName));
    }

    [Fact]
    public void ToggleSelection_AddsAndRemovesItems()
    {
        var viewModel = CreateViewModel();
        viewModel.ApplyEntries(new[] { Entry("a"), Entry("b") });

        viewModel.SelectOnly(viewModel.Items[0]);
        viewModel.ToggleSelection(viewModel.Items[1]);
        viewModel.ToggleSelection(viewModel.Items[0]);

        Assert.Equal("b", Assert.Single(viewModel.SelectedItems).DisplayName);
    }

    private static FenceViewModel CreateViewModel(IIconLoader? iconLoader = null) =>
        new(new FenceConfig { Title = "Test", FolderPath = @"C:\Fence" }, iconLoader ?? new RecordingIconLoader());

    private static string PathOf(string name) => $@"C:\Fence\{name}";

    private static FolderEntry Entry(string name, long size = 1) =>
        new(PathOf(name), name, false, size, new DateTime(2026, 1, 1));

    private sealed class RecordingIconLoader : IIconLoader
    {
        public List<string> RequestedPaths { get; } = new();

        public void Request(string path, int pixelSize, Action<ImageSource?> onLoaded) => RequestedPaths.Add(path);
    }
}
