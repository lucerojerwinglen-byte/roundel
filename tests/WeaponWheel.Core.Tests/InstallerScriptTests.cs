using System.Text.RegularExpressions;
using Xunit;

namespace WeaponWheel.Core.Tests;

/// <summary>#48: installer/Roundel.iss (Inno Setup) installs the published Roundel per-user, with optional startup shortcut.</summary>
public class InstallerScriptTests
{
    private const string Iss = @"installer\Roundel.iss";

    private static string[] Lines() =>
        RepoFiles.Read(Iss).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith(';')).ToArray();

    private static List<string> Section(string name)
    {
        var res = new List<string>();
        var inside = false;
        foreach (var l in Lines())
        {
            if (l.StartsWith('[') && l.EndsWith(']')) { inside = l.Equals($"[{name}]", StringComparison.OrdinalIgnoreCase); continue; }
            if (inside) res.Add(l);
        }
        return res;
    }

    private static string? Directive(string key)
    {
        foreach (var l in Section("Setup"))
        {
            var i = l.IndexOf('=');
            if (i > 0 && l[..i].Trim().Equals(key, StringComparison.OrdinalIgnoreCase)) return l[(i + 1)..].Trim().Trim('"');
        }
        return null;
    }

    private static void AssertDirective(string key, string expected) =>
        Assert.Equal(expected, Directive(key), ignoreCase: true);

    /// <summary>Splits an Inno parameter line ("Name: "x"; Flags: a b") into key/value pairs (semicolons inside quotes are kept).</summary>
    private static Dictionary<string, string> Params(string line)
    {
        var parts = new List<string>();
        var cur = new System.Text.StringBuilder();
        var q = false;
        foreach (var c in line)
        {
            if (c == '"') q = !q;
            if (c == ';' && !q) { parts.Add(cur.ToString()); cur.Clear(); } else cur.Append(c);
        }
        parts.Add(cur.ToString());
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in parts)
        {
            var i = p.IndexOf(':');
            if (i <= 0) continue;
            d[p[..i].Trim()] = p[(i + 1)..].Trim().Trim('"');
        }
        return d;
    }

    private static string[] Flags(Dictionary<string, string> p) =>
        p.TryGetValue("Flags", out var f) ? f.Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();

    private static bool Has(string[] flags, string flag) => flags.Contains(flag, StringComparer.OrdinalIgnoreCase);

    private static List<Dictionary<string, string>> Entries(string section) => Section(section).Select(Params).ToList();

    private static string Norm(string s) => s.Replace('/', '\\');

    [Fact]
    public void Installer_installs_per_user_without_admin_into_the_program_files_of_the_user()
    {
        AssertDirective("PrivilegesRequired", "lowest");
        AssertDirective("DefaultDirName", @"{autopf}\Roundel");
    }

    [Fact]
    public void Installer_runs_as_a_64_bit_install_on_x64_compatible_machines()
    {
        AssertDirective("ArchitecturesAllowed", "x64compatible");
        AssertDirective("ArchitecturesInstallIn64BitMode", "x64compatible");
    }

    [Fact]
    public void Installer_copies_the_whole_publish_folder_recursively()
    {
        var f = Entries("Files").FirstOrDefault(e => e.TryGetValue("Source", out var s) && Norm(s) == @"..\publish\*");
        Assert.NotNull(f);
        Assert.Equal("{app}", f!.GetValueOrDefault("DestDir"), ignoreCase: true);
        var flags = Flags(f!);
        foreach (var want in new[] { "recursesubdirs", "createallsubdirs", "ignoreversion" })
            Assert.True(Has(flags, want), $"[Files] flags missing {want}: {string.Join(' ', flags)}");
    }

    [Fact]
    public void Installer_adds_a_Start_menu_shortcut_to_Roundel_exe()
    {
        var i = Entries("Icons").FirstOrDefault(e => e.TryGetValue("Name", out var n) && string.Equals(n, @"{autoprograms}\Roundel", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(i);
        Assert.Equal(@"{app}\Roundel.exe", i!.GetValueOrDefault("Filename"), ignoreCase: true);
    }

    [Fact]
    public void Installer_offers_a_startup_task_that_is_ticked_by_default_and_uses_a_startup_shortcut()
    {
        var task = Entries("Tasks").FirstOrDefault(e => e.GetValueOrDefault("Description") == "Start Roundel when Windows starts");
        Assert.NotNull(task);
        Assert.False(Has(Flags(task!), "unchecked"), "startup task must not be unchecked");
        var name = task!.GetValueOrDefault("Name");
        Assert.False(string.IsNullOrEmpty(name), "task has no Name");

        var icon = Entries("Icons").FirstOrDefault(e => (e.GetValueOrDefault("Name") ?? "").StartsWith("{userstartup}", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(icon);
        Assert.Equal(name, icon!.GetValueOrDefault("Tasks"), ignoreCase: true);
        Assert.Equal(@"{app}\Roundel.exe", icon.GetValueOrDefault("Filename"), ignoreCase: true);
    }

    [Fact]
    public void Installer_does_not_use_the_registry_for_startup()
    {
        var text = string.Join("\n", Lines());
        Assert.DoesNotContain("[Registry]", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HKCU", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HKLM", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Installer_offers_to_launch_Roundel_after_install_but_not_in_silent_mode()
    {
        var r = Entries("Run").FirstOrDefault(e => (e.GetValueOrDefault("Filename") ?? "").Equals(@"{app}\Roundel.exe", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(r);
        Assert.Equal("Launch Roundel", r!.GetValueOrDefault("Description"));
        var flags = Flags(r);
        foreach (var want in new[] { "postinstall", "skipifsilent", "nowait" })
            Assert.True(Has(flags, want), $"[Run] flags missing {want}: {string.Join(' ', flags)}");
        Assert.False(Has(flags, "unchecked"), "launch must not be unchecked");
    }

    [Fact]
    public void Installer_stops_a_running_Roundel_with_taskkill_on_uninstall()
    {
        var u = Entries("UninstallRun").FirstOrDefault(e => (e.GetValueOrDefault("Filename") ?? "").Contains("taskkill", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(u);
        var ps = u!.GetValueOrDefault("Parameters") ?? "";
        Assert.Matches(new Regex(@"/IM\s+""*Roundel\.exe", RegexOptions.IgnoreCase), ps);
        Assert.Matches(new Regex(@"(^|\s)/F(\s|$)", RegexOptions.IgnoreCase), ps);
        Assert.True(Has(Flags(u), "runhidden"), "taskkill should be runhidden");
        Assert.False(string.IsNullOrEmpty(u.GetValueOrDefault("RunOnceId")), "RunOnceId missing");
    }

    [Fact]
    public void Installer_uses_the_Roundel_icon_for_setup_and_uninstall()
    {
        var icon = Directive("SetupIconFile");
        Assert.NotNull(icon);
        Assert.EndsWith(@"src\WeaponWheel\Assets\roundel.ico", Norm(icon!), StringComparison.OrdinalIgnoreCase);
        var resolved = Path.GetFullPath(Path.Combine(RepoFiles.Path_("installer"), Norm(icon)));
        Assert.True(File.Exists(resolved), $"icon not found at {resolved}");
        AssertDirective("UninstallDisplayIcon", @"{app}\Roundel.exe");
    }

    [Fact]
    public void Installer_has_a_fixed_AppId_so_upgrades_replace_the_same_Roundel_install()
    {
        AssertDirective("AppId", "{{7AB7D17D-F3C8-4D83-8C25-3AD7ECB5F4CE}");
    }

    [Fact]
    public void Installer_version_comes_from_one_define_that_matches_the_csproj_version()
    {
        var m = Regex.Match(RepoFiles.Read(Iss), "^\\s*#define\\s+MyAppVersion\\s+\"([^\"]+)\"", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        Assert.True(m.Success, "no #define MyAppVersion \"x\" found");
        Assert.Equal(RepoFiles.CsprojVersion(), m.Groups[1].Value);
        AssertDirective("AppVersion", "{#MyAppVersion}");
        AssertDirective("OutputBaseFilename", "RoundelSetup-{#MyAppVersion}");
        AssertDirective("OutputDir", @"..\dist");
        AssertDirective("AppName", "Roundel");
    }
}
