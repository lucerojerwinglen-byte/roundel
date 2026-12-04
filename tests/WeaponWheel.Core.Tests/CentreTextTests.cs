using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Disc centre text for the aimed slice (ticket #20).
public class CentreTextTests
{
    [Fact]
    public void A_faded_pin_shows_the_app_name_from_its_key_and_Not_running()
    {
        var text = CentreText.For(null, null, @"C:\Apps\Spotify\spotify.exe");

        Assert.Equal("Spotify", text.Name);
        Assert.Equal("Not running", text.Title);
    }

    [Fact]
    public void A_shown_window_wins_over_a_faded_pin_key()
    {
        var text = CentreText.For("Chrome", "Inbox - Mail", null);

        Assert.Equal("Chrome", text.Name);
        Assert.Equal("Inbox - Mail", text.Title);
    }

    [Fact]
    public void Nothing_aimed_says_Aim_at_an_app_with_an_empty_name()
    {
        var text = CentreText.For(null, null, null);

        Assert.Equal("", text.Name);
        Assert.Equal("Aim at an app", text.Title);
    }

    [Fact]
    public void AppNameFromPath_takes_the_file_name_without_extension_and_capitalises_it()
    {
        Assert.Equal("Code", CentreText.AppNameFromPath(@"C:\Program Files\Code\code.exe"));
    }

    [Fact]
    public void AppNameFromPath_gives_a_question_mark_for_null_or_empty()
    {
        Assert.Equal("?", CentreText.AppNameFromPath(null));
        Assert.Equal("?", CentreText.AppNameFromPath(""));
    }

    [Fact]
    public void AppNameFromPath_keeps_a_name_that_is_already_capital()
    {
        Assert.Equal("Chrome", CentreText.AppNameFromPath(@"D:\X\Chrome.EXE"));
    }

    [Fact]
    public void AppNameFromProcessName_capitalises_a_bare_name_and_matches_the_path_rule()
    {
        Assert.Equal("Spotify", CentreText.AppNameFromProcessName("spotify"));
        Assert.Equal("?", CentreText.AppNameFromProcessName(""));
        // One rule: a running app (process name) and its closed pin (path) show the same name.
        Assert.Equal(
            CentreText.AppNameFromPath(@"C:\Apps\spotify.exe"),
            CentreText.AppNameFromProcessName("spotify"));
    }

    [Fact]
    public void An_empty_faded_pin_key_shows_a_question_mark_and_Not_running()
    {
        var text = CentreText.For(null, null, "");

        Assert.Equal("?", text.Name);
        Assert.Equal("Not running", text.Title);
    }
}
