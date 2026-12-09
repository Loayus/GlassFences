using GlassFences.Services;
using Microsoft.Win32;

namespace GlassFences.Tests;

/// <summary>Runs against a throw-away registry key, never against the real "Run" list.</summary>
public sealed class StartupRegistrationTests : IDisposable
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ExecutablePath = @"C:\Outils\GlassFences\GlassFences.exe";

    private const string TestsKeyPath = @"Software\GlassFences.Tests";

    private readonly string _rootPath = $@"{TestsKeyPath}\{Guid.NewGuid():N}";
    private readonly RegistryKey _root;
    private readonly StartupRegistration _registration;

    public StartupRegistrationTests()
    {
        _root = Registry.CurrentUser.CreateSubKey(_rootPath);
        _registration = new StartupRegistration(_root);
    }

    public void Dispose()
    {
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_rootPath, throwOnMissingSubKey: false);

        // Other test classes may be using the shared parent at the same time: remove it only once it is empty.
        using var testsKey = Registry.CurrentUser.OpenSubKey(TestsKeyPath);
        if (testsKey is { SubKeyCount: 0, ValueCount: 0 })
        {
            testsKey.Dispose();
            try
            {
                Registry.CurrentUser.DeleteSubKey(TestsKeyPath, throwOnMissingSubKey: false);
            }
            catch (InvalidOperationException)
            {
                // Another test created a subkey in the meantime; it will remove the parent itself.
            }
        }
    }

    [Fact]
    public void BuildCommand_QuotesThePathAndMarksTheLaunch()
    {
        Assert.Equal("\"C:\\Outils\\GlassFences\\GlassFences.exe\" --startup", StartupRegistration.BuildCommand(ExecutablePath));
    }

    [Fact]
    public void Register_WritesTheRunEntry()
    {
        _registration.Register(ExecutablePath, shouldOverrideUserChoice: false);

        Assert.True(_registration.IsRegistered());
        using var key = _root.OpenSubKey(RunKeyPath);
        Assert.Equal(StartupRegistration.BuildCommand(ExecutablePath), key!.GetValue(StartupRegistration.ValueName));
    }

    [Fact]
    public void Register_FollowsAMovedExecutable()
    {
        _registration.Register(@"C:\Ancien\GlassFences.exe", shouldOverrideUserChoice: false);

        _registration.Register(ExecutablePath, shouldOverrideUserChoice: false);

        using var key = _root.OpenSubKey(RunKeyPath);
        Assert.Equal(StartupRegistration.BuildCommand(ExecutablePath), key!.GetValue(StartupRegistration.ValueName));
    }

    [Fact]
    public void Unregister_RemovesTheEntry()
    {
        _registration.Register(ExecutablePath, shouldOverrideUserChoice: false);

        _registration.Unregister();

        Assert.False(_registration.IsRegistered());
    }

    [Fact]
    public void Unregister_WithoutEntry_DoesNothing()
    {
        _registration.Unregister();

        Assert.False(_registration.IsRegistered());
    }

    [Theory]
    [InlineData(new byte[] { 3, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 7, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 2, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, false)]
    public void IsDisabledByUser_ReadsTheTaskManagerChoice(byte[] state, bool isDisabled)
    {
        SetApprovedState(state);

        Assert.Equal(isDisabled, _registration.IsDisabledByUser());
    }

    [Fact]
    public void Register_KeepsTheTaskManagerChoice_WhenNotOverriding()
    {
        SetApprovedState(new byte[] { 3, 0, 0, 0 });

        _registration.Register(ExecutablePath, shouldOverrideUserChoice: false);

        Assert.True(_registration.IsDisabledByUser());
    }

    [Fact]
    public void Register_ClearsTheTaskManagerChoice_WhenOverriding()
    {
        SetApprovedState(new byte[] { 3, 0, 0, 0 });

        _registration.Register(ExecutablePath, shouldOverrideUserChoice: true);

        Assert.False(_registration.IsDisabledByUser());
    }

    private void SetApprovedState(byte[] state)
    {
        using var key = _root.CreateSubKey(ApprovedKeyPath);
        key.SetValue(StartupRegistration.ValueName, state, RegistryValueKind.Binary);
    }
}
