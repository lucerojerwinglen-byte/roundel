using Xunit;

namespace WeaponWheel.Core.Tests;

/// <summary>#49: the README tells a new user how to install, use and uninstall Roundel, and keeps the Safety section.</summary>
public class ReadmeTests
{
    private static string Section(string heading)
    {
        var lines = RepoFiles.Read("README.md").Replace("\r", "").Split('\n');
        var start = Array.FindIndex(lines, l => l.Trim().Equals($"## {heading}", StringComparison.OrdinalIgnoreCase));
        Assert.True(start >= 0, $"README has no '## {heading}' heading");
        var rest = lines.Skip(start + 1).TakeWhile(l => !l.StartsWith("## "));
        return string.Join('\n', rest);
    }

    [Fact]
    public void Readme_Install_section_points_to_Releases_and_explains_the_SmartScreen_More_info_and_Run_anyway_steps()
    {
        var s = Section("Install");
        Assert.Contains("Releases", s);
        Assert.Contains("More info", s);
        Assert.Contains("Run anyway", s);
        Assert.Contains("RoundelSetup", s);
    }

    [Fact]
    public void Readme_Use_section_mentions_Alt_Tab_the_tray_and_how_to_pick()
    {
        var s = Section("Use");
        Assert.Contains("Alt+Tab", s);
        Assert.Contains("tray", s, StringComparison.OrdinalIgnoreCase);
        Assert.True(s.Contains("release", StringComparison.OrdinalIgnoreCase) || s.Contains("tap", StringComparison.OrdinalIgnoreCase),
            "Use section should mention release or tap");
    }

    [Fact]
    public void Readme_Uninstall_section_points_to_Settings_and_Apps()
    {
        var s = Section("Uninstall");
        Assert.Contains("Settings", s);
        Assert.Contains("Apps", s);
    }

    [Fact] // #51
    public void Readme_Uninstall_section_says_pins_are_kept_and_where_they_live()
    {
        var s = Section("Uninstall");
        Assert.Contains("pins", s, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(@"%AppData%\WeaponWheel", s);
    }

    [Fact]
    public void Readme_Safety_section_still_links_the_security_note() => Assert.Contains("docs/security.md", Section("Safety"));
}
