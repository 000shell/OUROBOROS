using System.Runtime.InteropServices;

namespace Ouroboros.Core.Cleanup;

public sealed class CleanupCategory
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Contains { get; init; }
    public required string WhyItExists { get; init; }
    public required string AfterDeletion { get; init; }
    public bool Recreated { get; init; } = true;
    public bool MayCauseStutter { get; init; }
    public bool PermanentLoss { get; init; }
    public bool RequiresAdmin { get; init; }
    /// <summary>Folders to scan. Environment variables are expanded; "*" segments match subfolders (browser profiles).</summary>
    public required string[] Roots { get; init; }
    /// <summary>Only files matching these patterns are candidates. Default: all files.</summary>
    public string[] Patterns { get; init; } = ["*"];
    /// <summary>Skip files modified more recently than this (files likely in use).</summary>
    public TimeSpan MinAge { get; init; } = TimeSpan.Zero;
    public bool IsRecycleBin { get; init; }
}

public sealed record CleanupFile(string Path, long Size, DateTime Modified);

public sealed class ScanResult
{
    public required CleanupCategory Category { get; init; }
    public List<CleanupFile> Files { get; } = [];
    public List<string> ResolvedRoots { get; } = [];
    public long TotalBytes => Category.IsRecycleBin ? RecycleBinBytes : Files.Sum(f => f.Size);
    public long RecycleBinBytes { get; set; }
    public long RecycleBinItems { get; set; }
    public List<string> Errors { get; } = [];
}

public sealed record DeleteResult(int Deleted, long FreedBytes, int SkippedLocked, int SkippedExcluded, List<string> Errors);

/// <summary>
/// Interactive cleanup (spec 10.5): scan builds a preview, the user selects and excludes, delete only touches
/// previewed files inside the category roots, never follows links and skips locked files.
/// </summary>
public static class CleanupEngine
{
    private static string L(string p) => Environment.ExpandEnvironmentVariables(p);

    public static readonly IReadOnlyList<CleanupCategory> Categories =
    [
        new()
        {
            Id = "user-temp", Name = "User temporary files", Roots = [@"%TEMP%"], MinAge = TimeSpan.FromHours(24),
            Contains = "Files that programs and installers create while they run.",
            WhyItExists = "Programs need scratch space. Many never delete their own files.",
            AfterDeletion = "Programs recreate what they need. Files changed in the last 24 hours are skipped because they may be in use."
        },
        new()
        {
            Id = "windows-temp", Name = "Windows temporary files", Roots = [@"%SystemRoot%\Temp"], MinAge = TimeSpan.FromHours(24), RequiresAdmin = true,
            Contains = "Temporary files created by Windows services and installers.",
            WhyItExists = "System components need scratch space.",
            AfterDeletion = "Windows recreates what it needs. Recent files are skipped."
        },
        new()
        {
            Id = "dx-shader", Name = "DirectX shader cache", Roots = [@"%LocalAppData%\D3DSCache"], MayCauseStutter = true,
            Contains = "Compiled DirectX shaders stored by Windows.",
            WhyItExists = "Saves recompiling shaders every time a game starts.",
            AfterDeletion = "Games recompile shaders: expect longer loads and some stutter the first time. Clean only after a driver update or when a game shows graphics glitches."
        },
        new()
        {
            Id = "nvidia-shader", Name = "NVIDIA shader cache",
            Roots = [@"%LocalAppData%\NVIDIA\DXCache", @"%LocalAppData%\NVIDIA\GLCache", @"%ProgramData%\NVIDIA Corporation\NV_Cache"], MayCauseStutter = true,
            Contains = "Shaders compiled by the NVIDIA driver for DirectX and OpenGL.",
            WhyItExists = "Avoids recompiling shaders on every launch.",
            AfterDeletion = "The driver rebuilds the cache while you play; the first sessions stutter more. Useful after a driver update."
        },
        new()
        {
            Id = "amd-shader", Name = "AMD shader cache",
            Roots = [@"%LocalAppData%\AMD\DxCache", @"%LocalAppData%\AMD\DxcCache", @"%LocalAppData%\AMD\VkCache", @"%LocalAppData%\AMD\GLCache"], MayCauseStutter = true,
            Contains = "Shaders compiled by the AMD driver.",
            WhyItExists = "Avoids recompiling shaders on every launch.",
            AfterDeletion = "The driver rebuilds the cache while you play; the first sessions stutter more."
        },
        new()
        {
            Id = "intel-shader", Name = "Intel shader cache",
            Roots = [@"%UserProfile%\AppData\LocalLow\Intel\ShaderCache"], MayCauseStutter = true,
            Contains = "Shaders compiled by the Intel graphics driver.",
            WhyItExists = "Avoids recompiling shaders on every launch.",
            AfterDeletion = "The driver rebuilds the cache while you play."
        },
        new()
        {
            Id = "thumbnails", Name = "Thumbnail cache", Roots = [@"%LocalAppData%\Microsoft\Windows\Explorer"], Patterns = ["thumbcache_*.db"],
            Contains = "Small previews of pictures and videos shown in File Explorer.",
            WhyItExists = "Explorer shows previews without reading every file again.",
            AfterDeletion = "Explorer rebuilds previews when you open folders. Files in use by Explorer are skipped."
        },
        new()
        {
            Id = "recycle-bin", Name = "Recycle Bin", Roots = [], IsRecycleBin = true, Recreated = false, PermanentLoss = true,
            Contains = "Files you deleted, on all drives.",
            WhyItExists = "Lets you recover deleted files.",
            AfterDeletion = "The files are gone for good. Check the Recycle Bin before cleaning it."
        },
        new()
        {
            Id = "wu-download", Name = "Windows Update download cache", Roots = [@"%SystemRoot%\SoftwareDistribution\Download"], RequiresAdmin = true,
            Contains = "Update packages Windows already downloaded.",
            WhyItExists = "Windows keeps packages until installation finishes.",
            AfterDeletion = "Pending updates download again. Files locked by an update in progress are skipped."
        },
        new()
        {
            Id = "browser-cache", Name = "Browser caches (Chrome, Edge, Brave, Firefox)",
            Roots =
            [
                @"%LocalAppData%\Google\Chrome\User Data\*\Cache", @"%LocalAppData%\Google\Chrome\User Data\*\Code Cache",
                @"%LocalAppData%\Microsoft\Edge\User Data\*\Cache", @"%LocalAppData%\Microsoft\Edge\User Data\*\Code Cache",
                @"%LocalAppData%\BraveSoftware\Brave-Browser\User Data\*\Cache", @"%LocalAppData%\Mozilla\Firefox\Profiles\*\cache2"
            ],
            Contains = "Copies of web pages, images and scripts. Only the cache folders: never passwords, cookies, history or bookmarks.",
            WhyItExists = "Pages load faster on the next visit.",
            AfterDeletion = "Websites load slower once. Close the browser first, otherwise files in use are skipped."
        },
        new()
        {
            Id = "crash-dumps", Name = "Crash dumps",
            Roots = [@"%LocalAppData%\CrashDumps", @"%SystemRoot%\Minidump"], RequiresAdmin = true, Recreated = false, PermanentLoss = true,
            Contains = "Memory dumps written when a program or Windows crashed.",
            WhyItExists = "Developers and support use them to find the cause of a crash.",
            AfterDeletion = "You lose the data needed to diagnose past crashes. Keep them if you are troubleshooting blue screens."
        },
        new()
        {
            Id = "wer", Name = "Windows Error Reporting files",
            Roots = [@"%ProgramData%\Microsoft\Windows\WER\ReportArchive", @"%ProgramData%\Microsoft\Windows\WER\ReportQueue"], RequiresAdmin = true, Recreated = false,
            Contains = "Error reports, sent or queued.",
            WhyItExists = "Windows keeps reports so they can be sent to Microsoft or reviewed.",
            AfterDeletion = "Old reports are removed; new crashes create new reports."
        },
        new()
        {
            Id = "cbs-logs", Name = "Old Windows servicing logs", Roots = [@"%SystemRoot%\Logs\CBS"], Patterns = ["*.log", "*.cab"],
            MinAge = TimeSpan.FromDays(7), RequiresAdmin = true, Recreated = false,
            Contains = "Logs from Windows component installs and updates (CBS).",
            WhyItExists = "Used to troubleshoot failed updates.",
            AfterDeletion = "Logs older than 7 days are removed. The current log is in use and skipped."
        }
    ];

    // ---------- path safety ----------

    private static readonly Lazy<string[]> ProtectedRoots = new(() =>
    {
        var sys = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var list = new List<string>
        {
            sys, Path.Combine(sys, "System32"), Path.Combine(sys, "SysWOW64"), Path.Combine(sys, "WinSxS"),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games"),
        };
        list.AddRange(DriveInfo.GetDrives().Select(d => d.RootDirectory.FullName));
        return list.Where(p => p.Length > 0).Select(Norm).Distinct().ToArray();
    });

    private static string Norm(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));

    /// <summary>A custom folder is allowed only if it is not a protected folder and contains none of them.</summary>
    public static string? CustomFolderProblem(string folder)
    {
        string full;
        try { full = Norm(folder); } catch { return "This is not a valid folder path."; }
        if (!Directory.Exists(full)) return "The folder does not exist.";
        if (new DirectoryInfo(full).Attributes.HasFlag(FileAttributes.ReparsePoint)) return "Links and junctions are not allowed.";
        foreach (var p in ProtectedRoots.Value)
        {
            if (string.Equals(full, p, StringComparison.OrdinalIgnoreCase)) return $"{full} is a protected folder.";
            if (p.StartsWith(full + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return $"{full} contains the protected folder {p}.";
        }
        var win = Norm(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        if (full.StartsWith(win + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return "Folders inside Windows cannot be added.";
        return null;
    }

    public static bool IsInside(string file, string root)
    {
        var f = Norm(file);
        var r = Norm(root);
        return f.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Existing folders of a category. A folder that is, or contains, a protected folder is skipped: with TEMP set to
    /// the root of a drive, "temporary files" would otherwise mean the whole drive.
    /// </summary>
    public static IEnumerable<string> ResolveRoots(CleanupCategory c) => Candidates(c).Where(r => !HoldsProtected(r));

    public static bool HoldsProtected(string folder) => ProtectedRoots.Value.Any(p =>
        string.Equals(folder, p, StringComparison.OrdinalIgnoreCase) || p.StartsWith(folder.TrimEnd('\\') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> Candidates(CleanupCategory c)
    {
        foreach (var raw in c.Roots)
        {
            var expanded = L(raw);
            var star = expanded.IndexOf(@"\*\", StringComparison.Ordinal);
            if (star < 0) { if (Directory.Exists(expanded)) yield return Norm(expanded); continue; }
            var parent = expanded[..star];
            var rest = expanded[(star + 3)..];
            if (!Directory.Exists(parent)) continue;
            foreach (var d in Directory.EnumerateDirectories(parent, "*", new EnumerationOptions { IgnoreInaccessible = true }))
            {
                var candidate = Path.Combine(d, rest);
                if (Directory.Exists(candidate)) yield return Norm(candidate);
            }
        }
    }

    // ---------- scan / delete ----------

    public static ScanResult Scan(CleanupCategory c, CancellationToken ct = default)
    {
        var r = new ScanResult { Category = c };
        if (c.IsRecycleBin)
        {
            var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
            if (SHQueryRecycleBin(null, ref info) == 0) { r.RecycleBinBytes = info.i64Size; r.RecycleBinItems = info.i64NumItems; }
            else r.Errors.Add("Could not read the Recycle Bin size.");
            return r;
        }
        var cutoff = DateTime.Now - c.MinAge;
        foreach (var root in ResolveRoots(c))
        {
            r.ResolvedRoots.Add(root);
            var opts = new EnumerationOptions
            {
                RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
            };
            foreach (var pattern in c.Patterns)
            {
                IEnumerable<string> files;
                try { files = Directory.EnumerateFiles(root, pattern, opts).ToList(); } // read here, so a folder that vanishes is reported and not thrown
                catch (Exception e) { r.Errors.Add($"{root}: {e.Message}"); continue; }
                foreach (var f in files)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var fi = new FileInfo(f);
                        if (fi.LastWriteTime > cutoff) continue;
                        r.Files.Add(new(fi.FullName, fi.Length, fi.LastWriteTime));
                    }
                    catch { /* vanished or unreadable */ }
                }
            }
        }
        return r;
    }

    /// <summary>Deletes previewed files except exclusions. Re-checks every path is inside a scanned root and not a link.</summary>
    public static DeleteResult Delete(ScanResult scan, ISet<string> excluded, CancellationToken ct = default)
    {
        if (scan.Category.IsRecycleBin)
        {
            var hr = SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4); // no confirmation, no progress, no sound: the UI already confirmed
            return hr == 0 || hr == unchecked((int)0x8000FFFF) // E_UNEXPECTED is returned when the bin is already empty
                ? new(1, scan.RecycleBinBytes, 0, 0, [])
                : new(0, 0, 0, 0, [$"Emptying the Recycle Bin failed (0x{hr:X8})."]);
        }
        int deleted = 0, locked = 0, skipped = 0;
        long freed = 0;
        var errors = new List<string>();
        foreach (var f in scan.Files)
        {
            ct.ThrowIfCancellationRequested();
            if (excluded.Any(x => string.Equals(f.Path, x, StringComparison.OrdinalIgnoreCase) || IsInside(f.Path, x))) { skipped++; continue; }
            if (!scan.ResolvedRoots.Any(root => IsInside(f.Path, root))) { errors.Add($"Refused (outside category folders): {f.Path}"); continue; }
            try
            {
                var fi = new FileInfo(f.Path);
                if (!fi.Exists) continue;
                if (fi.Attributes.HasFlag(FileAttributes.ReparsePoint)) { skipped++; continue; }
                if (fi.IsReadOnly) fi.IsReadOnly = false;
                fi.Delete();
                deleted++;
                freed += f.Size;
            }
            catch (IOException) { locked++; }
            catch (UnauthorizedAccessException) { locked++; }
        }
        foreach (var root in scan.ResolvedRoots) RemoveEmptyDirs(root, true, DateTime.Now - scan.Category.MinAge);
        return new(deleted, freed, locked, skipped, errors);
    }

    /// <summary>Folders created after the cutoff stay: an installer may be about to use them.</summary>
    private static void RemoveEmptyDirs(string dir, bool top, DateTime cutoff)
    {
        try
        {
            if (new DirectoryInfo(dir).Attributes.HasFlag(FileAttributes.ReparsePoint)) return;
            foreach (var d in Directory.EnumerateDirectories(dir)) RemoveEmptyDirs(d, false, cutoff);
            if (!top && Directory.GetCreationTime(dir) <= cutoff && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch { /* in use or no access: leave it */ }
    }

    public static CleanupCategory Custom(string folder) => new()
    {
        Id = "custom:" + folder, Name = $"Custom folder: {folder}", Roots = [folder], Recreated = false, PermanentLoss = true,
        Contains = "Every file in a folder you added.", WhyItExists = "Added by you.",
        AfterDeletion = "Files are deleted permanently (not moved to the Recycle Bin)."
    };

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? root, ref SHQUERYRBINFO info);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? root, uint flags);
}
