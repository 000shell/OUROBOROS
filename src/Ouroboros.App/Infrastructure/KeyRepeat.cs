using Ouroboros.Core.Engine;

namespace Ouroboros.App.Infrastructure;

/// <summary>Key repeat values chosen with the gear on the two key repeat cards. The defaults are the recommended ones.</summary>
public sealed class KeyRepeat
{
    public const string Fast = "input.keyboard.fast-repeat", Turbo = "input.keyboard.turbo-repeat";

    /// <summary>Windows steps: 0 to 3 for the delay (250 to 1000 ms), 0 to 31 for the speed (about 2.5 to 30 per second).</summary>
    public int FastDelay { get; set; }
    public int FastSpeed { get; set; } = 31;
    /// <summary>Filter Keys times, in milliseconds.</summary>
    public int TurboDelay { get; set; } = 200;
    public int TurboInterval { get; set; } = 15;

    public static double FastDelayMs(double step) => 250 + 250 * step;
    public static double FastRate(double step) => 2.5 + step * 27.5 / 31;

    /// <summary>Delay in ms and repeats per second of one of the two tweaks.</summary>
    public (double Delay, double Rate) Of(string id) => id == Fast ? (FastDelayMs(FastDelay), FastRate(FastSpeed)) : (TurboDelay, 1000.0 / TurboInterval);

    public void SetTargets(TweakEngine engine)
    {
        FastDelay = Math.Clamp(FastDelay, 0, 3);
        FastSpeed = Math.Clamp(FastSpeed, 0, 31);
        TurboDelay = Math.Clamp(TurboDelay, 150, 500);
        TurboInterval = Math.Clamp(TurboInterval, 10, 32);
        engine.Retarget(Fast, new Dictionary<string, string> { ["KeyboardDelay"] = $"{FastDelay}", ["KeyboardSpeed"] = $"{FastSpeed}" });
        engine.Retarget(Turbo, new Dictionary<string, string> { ["AutoRepeatDelay"] = $"{TurboDelay}", ["AutoRepeatRate"] = $"{TurboInterval}" });
    }
}
