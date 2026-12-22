namespace Ouroboros.App.Pages;

/// <summary>Explanations shown at the top of the hardware pages.</summary>
public static class Notes
{
    public const string Gpu =
        "NVIDIA settings are written to the global driver profile, the same place NVIDIA Control Panel uses. " +
        "Per-game profiles in the control panel still override them. Restore puts back the previous value, or the driver default if you never changed it.\n\n" +
        "AMD (Adrenalin): there is no public, stable API for global driver settings, so OUROBOROS gives guidance only. " +
        "For competitive games: Radeon Anti-Lag On (or Anti-Lag 2 in supported games), Radeon Chill and Boost Off, Enhanced Sync Off, " +
        "Wait for Vertical Refresh 'Off, unless application specifies'. Leave Radeon Super Resolution off unless you need upscaling.\n\n" +
        "Intel (Arc Control / Graphics Command Center): Low Latency Mode On in games without their own latency mode, " +
        "Vertical Sync 'Use application settings', and keep the driver up to date — Arc performance changes a lot between driver releases.";

    public const string Input =
        "Latency concepts: polling rate is how often the mouse reports (1000 Hz = every 1 ms). " +
        "Games using raw input read the mouse directly, so Windows pointer speed and acceleration do not affect them; " +
        "they only matter on the desktop and in games that use the Windows cursor. Keyboard repeat settings change how a held key repeats, not how fast a key press arrives.\n\n" +
        "The accessibility shortcut tweaks only stop Filter, Sticky and Toggle Keys from turning on by accident. The features themselves stay available in Settings > Accessibility. " +
        "If you rely on these shortcuts, do not apply them.";

    public const string Usb =
        "Connect mice and keyboards directly to ports on the motherboard rather than through hubs or front-panel extensions when possible. " +
        "A USB 2.0 port is fine for a 1000 Hz mouse; 4000-8000 Hz mice need a CPU that keeps up, and the extra interrupts can cost FPS in CPU-limited games.";

    public const string Network =
        "Ping to game servers is decided by your connection and route, not by Windows settings. " +
        "Most lag comes from the cable, Wi-Fi, a busy router or the provider: diagnose first. " +
        "These options remove adapter power saving that can cause short latency spikes or link drops. " +
        "Changes to adapter properties apply after a restart or when the adapter restarts.\n\n" +
        "Wi-Fi and Bluetooth can only be disabled while an Ethernet connection is active, so you are never left without a connection.";

    public const string Display =
        "Refresh rate (Hz) is how often the display draws a new image: 60 Hz = every 16.7 ms, 144 Hz = 6.9 ms, 240 Hz = 4.2 ms. " +
        "A higher refresh rate shows each frame sooner and lowers the average time from a frame being ready to it being visible.\n\n" +
        "Frame rate (FPS) is how many frames the game produces. Frame time is the time each frame takes; even frame times feel smoother than a higher but uneven average. " +
        "V-Sync waits for the display and adds latency; G-SYNC/FreeSync match the display to the game instead. " +
        "Displays shown here run below their highest refresh rate at the current resolution.";
}
