using System.Runtime.InteropServices;
using System.Text.Json;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Tweaks;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace Ouroboros.Core.Apps;

/// <summary>An app that comes with Windows and is safe to remove.</summary>
public sealed record KnownApp(string Package, string Name, string About, string Note = "");
public sealed record InstalledApp(KnownApp Known, string FullName, string FamilyName);
public sealed class RemovedApp
{
    public required string Name { get; init; }
    public required string FamilyName { get; init; }
    public DateTime RemovedUtc { get; init; }
}

/// <summary>
/// Removes preinstalled Store apps for the current user, one at a time. Only apps on this list are ever shown or
/// removed: system components, the Store, runtimes and Xbox sign-in (games need it) are not on it.
/// </summary>
public static class AppRemover
{
    public static readonly KnownApp[] Known =
    [
        new("Microsoft.Copilot", "Copilot", "Microsoft's AI assistant app."),
        new("Microsoft.BingNews", "News", "Microsoft News."),
        new("Microsoft.BingWeather", "Weather", "Microsoft Weather."),
        new("Microsoft.GetHelp", "Get Help", "Microsoft support app.", "Some Windows troubleshooters open in this app."),
        new("Microsoft.Getstarted", "Tips", "Tips for using Windows."),
        new("Microsoft.MicrosoftOfficeHub", "Microsoft 365", "Shortcut to Office online and its ads.", "Installed Office programs are not affected."),
        new("Microsoft.MicrosoftSolitaireCollection", "Solitaire Collection", "Card games with ads.", "Local progress is lost."),
        new("Microsoft.People", "People", "Old contacts app."),
        new("Microsoft.PowerAutomateDesktop", "Power Automate", "Task automation.", "Automations you created stop running."),
        new("Microsoft.Todos", "Microsoft To Do", "Task list.", "Tasks stay in your Microsoft account."),
        new("Microsoft.WindowsFeedbackHub", "Feedback Hub", "Sends feedback to Microsoft."),
        new("Microsoft.WindowsMaps", "Maps", "Old maps app."),
        new("Microsoft.ZuneVideo", "Movies & TV", "Video player.", "Check that you have another video player."),
        new("Microsoft.OutlookForWindows", "Outlook (new)", "The new mail app.", "Do not remove it if you read your mail here."),
        new("Microsoft.YourPhone", "Phone Link", "Connects your phone to the PC.", "Phone calls and messages stop showing on the PC."),
        new("Microsoft.SkypeApp", "Skype", "Discontinued by Microsoft."),
        new("Microsoft.MixedReality.Portal", "Mixed Reality Portal", "For discontinued VR headsets."),
        new("Microsoft.Microsoft3DViewer", "3D Viewer", "Opens 3D models."),
        new("Microsoft.549981C3F5F10", "Cortana", "Discontinued assistant."),
        new("Microsoft.Windows.DevHome", "Dev Home", "Discontinued tool for developers."),
        new("MicrosoftCorporationII.MicrosoftFamily", "Family", "Parental control app.", "Do not remove it if a child uses this PC."),
        new("MicrosoftCorporationII.QuickAssist", "Quick Assist", "Lets someone help you remotely."),
        new("MSTeams", "Teams", "Microsoft Teams.", "Do not remove it if you use Teams."),
        new("MicrosoftTeams", "Teams (old)", "The first Teams of Windows 11."),
        new("Clipchamp.Clipchamp", "Clipchamp", "Video editor.", "Projects saved only on this PC are lost."),
        new("7EE7776C.LinkedInforWindows", "LinkedIn", "Promoted app."),
        new("king.com.CandyCrushSaga", "Candy Crush Saga", "Promoted game."),
        new("king.com.CandyCrushSodaSaga", "Candy Crush Soda Saga", "Promoted game."),
        new("BytedancePte.Ltd.TikTok", "TikTok", "Promoted app."),
        new("Disney.37853FC22B2CE", "Disney+", "Promoted app."),
        new("Facebook.Facebook", "Facebook", "Promoted app."),
        new("Facebook.Instagram", "Instagram", "Promoted app."),
    ];

    /// <summary>Exact names only: a similar name must never match.</summary>
    internal static KnownApp? Match(string package) => Known.FirstOrDefault(k => k.Package.Equals(package, StringComparison.OrdinalIgnoreCase));

    public static List<InstalledApp> Installed()
    {
        var list = new List<InstalledApp>();
        foreach (var p in new PackageManager().FindPackagesForUser(""))
        {
            try
            {
                if (p.IsFramework || p.IsResourcePackage || p.SignatureKind == PackageSignatureKind.System) continue;
                if (Match(p.Id.Name) is { } k) list.Add(new(k, p.Id.FullName, p.Id.FamilyName));
            }
            catch (Exception e) when (e is COMException or FileNotFoundException or UnauthorizedAccessException) { } // damaged package: Windows cannot describe it
        }
        return list.DistinctBy(a => a.FamilyName).OrderBy(a => a.Known.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task Remove(InstalledApp app, StateStore store)
    {
        if (Match(app.FullName.Split('_')[0]) is null) throw new TweakException("This app is not on the list of apps that can be removed.");
        await Run(new PackageManager().RemovePackageAsync(app.FullName));
        var log = Removed(store).Where(r => r.FamilyName != app.FamilyName).Append(new RemovedApp { Name = app.Known.Name, FamilyName = app.FamilyName, RemovedUtc = DateTime.UtcNow });
        SaveRemoved(store, log);
        store.AppendHistory("app-removed", app.FamilyName, app.Known.Name);
    }

    /// <summary>Puts the app back when Windows still has its files. False: it has to be downloaded from the Microsoft Store.</summary>
    public static async Task<bool> TryReinstall(RemovedApp app, StateStore store)
    {
        if (Match(app.FamilyName.Split('_')[0]) is null) return false; // the list comes from disk
        try { await Run(new PackageManager().RegisterPackageByFamilyNameAsync(app.FamilyName, null, DeploymentOptions.None, null, null)); }
        catch (Exception e) when (e is TweakException or COMException or ArgumentException or FileNotFoundException) { return false; }
        store.AppendHistory("app-reinstalled", app.FamilyName, app.Name);
        return true;
    }

    public static string StoreLink(RemovedApp app) => "ms-windows-store://pdp/?PFN=" + Uri.EscapeDataString(app.FamilyName);

    /// <summary>Apps removed here that are still missing.</summary>
    public static List<RemovedApp> Missing(StateStore store, IEnumerable<InstalledApp> installed)
    {
        var have = installed.Select(a => a.FamilyName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Removed(store).Where(r => !have.Contains(r.FamilyName) && Match(r.FamilyName.Split('_')[0]) is not null).ToList();
    }

    private static string LogPath(StateStore store) => Path.Combine(store.Root, "removed-apps.json");

    internal static List<RemovedApp> Removed(StateStore store)
    {
        try { return File.Exists(LogPath(store)) ? JsonSerializer.Deserialize<List<RemovedApp>>(File.ReadAllText(LogPath(store)), TweakJson.Options) ?? [] : []; }
        catch (JsonException) { return []; }
    }

    internal static void SaveRemoved(StateStore store, IEnumerable<RemovedApp> apps) =>
        StateStore.WriteAtomic(LogPath(store), JsonSerializer.Serialize(apps.ToList(), TweakJson.Options));

    private static async Task Run(Windows.Foundation.IAsyncOperationWithProgress<DeploymentResult, DeploymentProgress> op)
    {
        var r = await op.AsTask();
        if (r.ExtendedErrorCode is { } e) throw new TweakException(string.IsNullOrWhiteSpace(r.ErrorText) ? e.Message : r.ErrorText, e);
    }
}
