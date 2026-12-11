using Ouroboros.Core.Platform;

namespace Ouroboros.Core.Tests;

/// <summary>Read-only checks against the real system. They never write.</summary>
public sealed class LiveReadOnlyTests
{
    private const string UsbSelectiveSuspendAc = "2a737441-1930-4402-8d77-b2bebba308a3/48e6b7a6-50f5-4782-a5d4-53bb8f07e226/ac";

    [Fact]
    public void Power_setting_is_readable_on_the_active_plan()
    {
        Assert.NotEqual(Guid.Empty, PowerSettings.ActiveScheme());
        Assert.NotNull(PowerSettings.Read(UsbSelectiveSuspendAc));
    }

    [Fact]
    public void Nvidia_drs_reads_without_error_when_the_driver_is_present()
    {
        if (!NvidiaDrs.Available) return; // no NVIDIA driver: nothing to check (CI runners)
        var v = NvidiaDrs.Read(0x1057EB71); // PREFERRED_PSTATE_ID; null = driver default
        Assert.True(v is null || v <= 5);
    }

    [Fact]
    public void Missing_device_reports_null_state()
    {
        Assert.Null(Devices.State(@"ROOT\OUROBOROS_DOES_NOT_EXIST\0000"));
    }

    [Fact]
    public void Primary_display_has_a_refresh_rate()
    {
        var hz = DisplayModes.Current(@"\.\DISPLAY1");
        if (hz is null) return; // headless CI
        Assert.InRange(hz.Value, 1, 1000);
    }
}

public sealed class GeneratedTweakTests
{
    [Fact]
    public void Display_id_round_trips_to_a_display_action()
    {
        var id = Ouroboros.Core.Hardware.GeneratedTweaks.DisplayId(new(@"\.\DISPLAY2", 1920, 1080, 60, 144));
        var t = Ouroboros.Core.Hardware.GeneratedTweaks.FromId(id)!;
        Assert.Equal(Ouroboros.Core.Tweaks.ActionType.Display, t.Actions[0].Type);
        Assert.Equal(@"\.\DISPLAY2", t.Actions[0].Key);
        Assert.Equal("144", Ouroboros.Core.Engine.TweakEngine.TargetData(t.Actions[0]));
        Assert.Empty(Ouroboros.Core.Tweaks.TweakRepository.Validate([t]));
    }

    [Fact]
    public void Malformed_or_hostile_ids_are_rejected()
    {
        Assert.Null(Ouroboros.Core.Hardware.GeneratedTweaks.FromId("nic:!!!"));
        Assert.Null(Ouroboros.Core.Hardware.GeneratedTweaks.FromId("nic:" + Convert.ToBase64String(@"..x|*EEE|0"u8.ToArray())));
        Assert.Null(Ouroboros.Core.Hardware.GeneratedTweaks.FromId("radio:abc"));
        Assert.Null(Ouroboros.Core.Hardware.GeneratedTweaks.FromId("usbpm:" + Convert.ToBase64String(@"VID_1&PID_2|VID_1\..\..\Services\x"u8.ToArray()).TrimEnd('=')));
    }
}
