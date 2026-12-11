using System.Text.Json;
using Microsoft.Win32;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Tests;

/// <summary>Runs against the real registry, inside a throwaway HKCU key that is deleted afterwards.</summary>
public sealed class LiveRegistryTests : IDisposable
{
    private const string Key = @"Software\OUROBOROS_Tests";
    private const string Path = @"HKCU\" + Key;
    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ouro-live-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Theory]
    [InlineData("DWord", "4294967295")]
    [InlineData("QWord", "18446744073709551615")]
    [InlineData("String", "hello")]
    [InlineData("ExpandString", "%SystemRoot%\\x")]
    [InlineData("MultiString", "a\0b")]
    [InlineData("Binary", "030000000000000000000000")]
    public void Round_trip_every_value_kind(string kind, string data)
    {
        var sys = LiveSystemAccess.Instance;
        sys.WriteValue(Path, "V", kind, data);
        Assert.Equal(new RegValue(kind, data), sys.ReadValue(Path, "V"));
        sys.DeleteValue(Path, "V");
        Assert.Null(sys.ReadValue(Path, "V"));
    }

    [Fact]
    public void Delete_on_missing_key_does_not_create_it()
    {
        LiveSystemAccess.Instance.DeleteValue(Path + @"\Nope", "V");
        Assert.False(LiveSystemAccess.Instance.KeyExists(Path + @"\Nope"));
    }

    [Fact]
    public void Engine_apply_and_restore_on_live_registry()
    {
        var sys = LiveSystemAccess.Instance;
        sys.WriteValue(Path, "Existing", "String", "original");
        var t = new TweakDefinition
        {
            Id = "live", Name = "live", Category = "T", Description = "d", Technical = "t", RequiresAdmin = false,
            Actions =
            [
                new TweakAction { Type = ActionType.Registry, Path = Path, Name = "Existing", Kind = "DWord", Value = JsonSerializer.SerializeToElement(1) },
                new TweakAction { Type = ActionType.Registry, Path = Path, Name = "New", Kind = "DWord", Value = JsonSerializer.SerializeToElement(2) }
            ]
        };
        var e = new TweakEngine([t], sys, new StateStore(_dir), new SystemContext("Intel", [], 19045, true));
        e.Apply("live");
        Assert.True(e.IsInTargetState("live"));
        e.Restore("live");
        Assert.Equal(new RegValue("String", "original"), sys.ReadValue(Path, "Existing"));
        Assert.Null(sys.ReadValue(Path, "New"));
    }

    [Fact]
    public void Paths_outside_supported_hives_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => LiveSystemAccess.Instance.ReadValue(@"HKXX\Software", "x"));
        Assert.Throws<ArgumentException>(() => LiveSystemAccess.Instance.ReadValue(@"HKCU\..\x", "x"));
    }
}
