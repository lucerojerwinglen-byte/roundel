using WeaponWheel.Core;
using Xunit;

namespace WeaponWheel.Core.Tests;

/// <summary>Guards the claims in docs/security.md (#38): Roundel's source has no network, registry, clipboard or
/// process-starting code, and its two app projects use no NuGet packages. A change that adds one fails here
/// and must update the security note (and be a deliberate decision).</summary>
public class SafetyScanTests
{
    private static readonly string[] Banned =
    {
        "System.Net", "HttpClient", "WebClient", "WebRequest", "Socket",
        "Microsoft.Win32.Registry", "RegistryKey", "Registry.",
        "Process.Start", "ProcessStartInfo",
        "Clipboard",
        "CopyFromScreen", "PrintWindow", "BitBlt", "RenderTargetBitmap",
        "Assembly.Load",
    };

    private static List<string> FindBanned(string text) => Banned.Where(b => text.Contains(b, StringComparison.Ordinal)).ToList();

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !(Directory.Exists(Path.Combine(dir.FullName, "src")) && Directory.Exists(Path.Combine(dir.FullName, "tests"))))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root not found");
    }

    private static IEnumerable<string> SourceFiles(string pattern) =>
        Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    [Fact]
    public void The_scanner_flags_banned_code()
    {
        Assert.Contains("HttpClient", FindBanned("var c = new HttpClient();"));
        Assert.Contains("Process.Start", FindBanned("System.Diagnostics.Process.Start(\"calc\");"));
        Assert.Empty(FindBanned("var x = 1 + 2;"));
    }

    [Fact]
    public void The_scan_sees_the_source_files()
    {
        Assert.True(SourceFiles("*.cs").Count() > 20, "expected to find the app's .cs files");
    }

    [Fact]
    public void No_source_file_uses_network_registry_clipboard_screen_capture_or_process_start()
    {
        var hits = SourceFiles("*.cs")
            .Select(f => (File: Path.GetRelativePath(RepoRoot(), f), Found: FindBanned(File.ReadAllText(f))))
            .Where(x => x.Found.Count > 0)
            .Select(x => $"{x.File}: {string.Join(", ", x.Found)}")
            .ToList();
        Assert.True(hits.Count == 0, "Banned code in source: " + string.Join("; ", hits));
    }

    [Fact]
    public void The_app_projects_use_no_NuGet_packages()
    {
        var withPackages = SourceFiles("*.csproj")
            .Where(f => File.ReadAllText(f).Contains("PackageReference", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(RepoRoot(), f))
            .ToList();
        Assert.True(withPackages.Count == 0, "Packages found in: " + string.Join(", ", withPackages));
    }
}
