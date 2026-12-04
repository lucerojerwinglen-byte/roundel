namespace WeaponWheel.Core.Tests;

// The product name users see (#32, ADR 0007): one constant, used everywhere.
public class AppNameTests
{
    [Fact]
    public void The_product_name_is_Roundel()
    {
        Assert.Equal("Roundel", AppInfo.Name);
    }

    [Fact]
    public void The_tray_text_says_Roundel_and_adds_paused_when_paused()
    {
        Assert.Equal("Roundel", AppInfo.TrayText(paused: false));
        Assert.Equal("Roundel (paused)", AppInfo.TrayText(paused: true));
    }

    [Theory]
    [InlineData(FailureKind.PinSaveFailed)]
    [InlineData(FailureKind.WindowCloseRefused)]
    [InlineData((FailureKind)99)] // the catch-all message
    public void No_failure_notice_uses_the_old_name(FailureKind kind)
    {
        var text = new FailureNotices().Report(kind);

        Assert.DoesNotContain("Weapon Wheel", text);
    }

    [Fact]
    public void The_pin_and_catch_all_notices_name_Roundel()
    {
        Assert.Contains("Roundel", new FailureNotices().Report(FailureKind.PinSaveFailed));
        Assert.Contains("Roundel", new FailureNotices().Report((FailureKind)99));
    }
}
