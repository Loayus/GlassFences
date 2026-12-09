using System.Windows.Media;
using GlassFences.Models;
using GlassFences.ViewModels;

namespace GlassFences.Tests;

public sealed class SettingsViewModelTests
{
    private static readonly Color Accent = Color.FromRgb(0x00, 0x78, 0xD4);

    private readonly AppSettings _settings = new();
    private readonly List<SettingsArea> _changes = new();
    private int _createdFences;

    [Fact]
    public void Switches_UpdateTheSettingsAndReportTheirArea()
    {
        var viewModel = CreateViewModel();

        viewModel.IsDesktopMenuEnabled = false;
        viewModel.IsDoubleClickHideEnabled = false;
        viewModel.IsSnappingEnabled = false;
        viewModel.IsStartWithWindowsEnabled = false;

        Assert.False(_settings.IsDesktopMenuEnabled);
        Assert.False(_settings.IsDoubleClickHideEnabled);
        Assert.False(_settings.IsSnappingEnabled);
        Assert.False(_settings.IsStartWithWindowsEnabled);
        Assert.Equal(new[] { SettingsArea.DesktopMenu, SettingsArea.DoubleClickHide, SettingsArea.Snapping, SettingsArea.Startup }, _changes);
    }

    [Fact]
    public void SettingTheSameValue_ReportsNothing()
    {
        var viewModel = CreateViewModel();

        viewModel.IsSnappingEnabled = true;

        Assert.Empty(_changes);
    }

    [Fact]
    public void Appearance_OnlyTheCheckedSegmentCounts()
    {
        var viewModel = CreateViewModel();
        var notified = new List<string?>();
        viewModel.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        viewModel.IsSystemAppearance = false;
        viewModel.IsDarkAppearance = true;

        Assert.Equal(AppearanceMode.Dark, _settings.Appearance);
        Assert.Equal(new[] { SettingsArea.Glass }, _changes);
        Assert.Contains(nameof(SettingsViewModel.IsSystemAppearance), notified);
    }

    [Fact]
    public void SelectedTint_MatchesTheStoredValueAndStoresTheChoice()
    {
        _settings.GlassTint = "ACCENT";
        var viewModel = CreateViewModel();

        Assert.Equal("accent", viewModel.SelectedTint?.Value);

        viewModel.SelectedTint = viewModel.Tints.Single(tint => tint.Name == "Violet");

        Assert.Equal("#BF5AF2", _settings.GlassTint);
        Assert.Equal(new[] { SettingsArea.Glass }, _changes);
    }

    [Fact]
    public void Tints_OfferAStoredCustomColour()
    {
        _settings.GlassTint = "#123456";

        var viewModel = CreateViewModel();

        var custom = Assert.Single(viewModel.Tints, tint => tint.Name == "Personnalisée");
        Assert.Equal(Color.FromRgb(0x12, 0x34, 0x56), custom.SwatchColor);
        Assert.Same(custom, viewModel.SelectedTint);
    }

    [Fact]
    public void Tints_TheNeutralTintIsStoredAsNothing()
    {
        _settings.GlassTint = "#0A84FF";
        var viewModel = CreateViewModel();

        viewModel.SelectedTint = viewModel.Tints.Single(tint => tint.IsNeutral);

        Assert.Null(_settings.GlassTint);
    }

    [Fact]
    public void Opacity_BecomingManual_StartsFromTheThemeDefault()
    {
        var viewModel = CreateViewModel(defaultOpacity: 0.34);

        viewModel.IsAutomaticOpacity = false;

        Assert.Equal(0.34, _settings.GlassOpacity!.Value, 3);
        Assert.Equal(34, viewModel.OpacityPercent);
        Assert.True(viewModel.IsManualOpacity);
    }

    [Fact]
    public void Opacity_SliderOnlyStoresWhileManual()
    {
        var viewModel = CreateViewModel();

        viewModel.OpacityPercent = 60;
        Assert.Null(_settings.GlassOpacity);

        viewModel.IsAutomaticOpacity = false;
        viewModel.OpacityPercent = 60.4;
        Assert.Equal(0.6, _settings.GlassOpacity!.Value, 3);
        Assert.Equal("60 %", viewModel.OpacityText.Replace('\u202F', ' ').Replace('\u00A0', ' '));
    }

    [Fact]
    public void Opacity_IsClampedToTheOfferedRange()
    {
        _settings.GlassOpacity = 0.5;
        var viewModel = CreateViewModel();

        viewModel.OpacityPercent = 99;

        Assert.Equal(SettingsViewModel.MaximumOpacityPercent, viewModel.OpacityPercent);
        Assert.Equal(SettingsViewModel.MaximumOpacityPercent / 100, _settings.GlassOpacity!.Value, 3);
    }

    [Fact]
    public void Opacity_BackToAutomatic_ForgetsTheValue()
    {
        _settings.GlassOpacity = 0.6;
        var viewModel = CreateViewModel(defaultOpacity: 0.22);

        viewModel.IsAutomaticOpacity = true;

        Assert.Null(_settings.GlassOpacity);
        Assert.Equal(22, viewModel.OpacityPercent);
    }

    [Fact]
    public void GridSize_IsRoundedToWholePixels()
    {
        var viewModel = CreateViewModel();

        viewModel.GridSize = 17.6;

        Assert.Equal(18, _settings.GridSize);
        Assert.Equal("18 px", viewModel.GridSizeText);
    }

    [Fact]
    public void IconSize_IsRoundedKeptInRangeAndReported()
    {
        var viewModel = CreateViewModel();

        viewModel.IconSize = 63.6;
        Assert.Equal(64, _settings.IconSize);
        Assert.Equal("64 px", viewModel.IconSizeText);

        viewModel.IconSize = 500;
        Assert.Equal(AppSettings.MaximumIconSize, _settings.IconSize);
        Assert.Equal(new[] { SettingsArea.IconSize, SettingsArea.IconSize }, _changes);
    }

    [Fact]
    public void IconSize_OutOfRangeInTheConfiguration_IsShownWithinTheRange()
    {
        _settings.IconSize = 4;

        Assert.Equal(AppSettings.MinimumIconSize, CreateViewModel().IconSize);
    }

    [Fact]
    public void FencesRootFolder_EmptyMeansTheDefaultFolder()
    {
        _settings.FencesRootFolder = @"D:\Fences";
        var viewModel = CreateViewModel();
        Assert.True(viewModel.HasCustomFencesRootFolder);

        viewModel.FencesRootFolder = "  ";

        Assert.Null(_settings.FencesRootFolder);
        Assert.False(viewModel.HasCustomFencesRootFolder);
        Assert.Equal(new[] { SettingsArea.Folders }, _changes);
    }

    [Fact]
    public void StartupBlockedByWindows_IsShownOnlyWhileTheOptionIsOn()
    {
        bool isDisabledByWindows = true;
        var viewModel = CreateViewModel(isStartupDisabledByWindows: () => isDisabledByWindows);
        Assert.True(viewModel.IsStartupBlockedByWindows);

        viewModel.IsStartWithWindowsEnabled = false;
        Assert.False(viewModel.IsStartupBlockedByWindows);

        // Turning it back on lets the application clear the Task Manager choice.
        isDisabledByWindows = false;
        viewModel.IsStartWithWindowsEnabled = true;
        Assert.False(viewModel.IsStartupBlockedByWindows);
    }

    [Fact]
    public void CreateFenceCommand_CreatesAFenceWithoutChangingTheSettings()
    {
        var viewModel = CreateViewModel();

        viewModel.CreateFenceCommand.Execute(null);

        Assert.Equal(1, _createdFences);
        Assert.Empty(_changes);
    }

    private SettingsViewModel CreateViewModel(double defaultOpacity = 0.3, Func<bool>? isStartupDisabledByWindows = null) =>
        new(_settings, Accent, defaultOpacity, isStartupDisabledByWindows ?? (() => false), _changes.Add, () => _createdFences++);
}
