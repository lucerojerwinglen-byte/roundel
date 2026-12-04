using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Tray balloon on failure, once per failure kind per session (ticket #19). One FailureNotices = one session.
public class FailureNoticesTests
{
    [Fact]
    public void First_report_of_pin_save_failed_returns_a_message()
    {
        var notices = new FailureNotices();

        var text = notices.Report(FailureKind.PinSaveFailed);

        Assert.False(string.IsNullOrWhiteSpace(text));
    }

    [Fact]
    public void First_report_of_window_close_refused_returns_a_message()
    {
        var notices = new FailureNotices();

        var text = notices.Report(FailureKind.WindowCloseRefused);

        Assert.False(string.IsNullOrWhiteSpace(text));
    }

    [Fact]
    public void The_two_failure_kinds_give_different_messages()
    {
        var notices = new FailureNotices();

        var pinText = notices.Report(FailureKind.PinSaveFailed);
        var closeText = notices.Report(FailureKind.WindowCloseRefused);

        Assert.NotEqual(pinText, closeText);
    }

    [Fact]
    public void Repeat_reports_of_the_same_kind_return_null()
    {
        var notices = new FailureNotices();
        notices.Report(FailureKind.PinSaveFailed);

        Assert.Null(notices.Report(FailureKind.PinSaveFailed));
        Assert.Null(notices.Report(FailureKind.PinSaveFailed));
    }

    [Fact]
    public void Reporting_one_kind_does_not_use_up_the_other_kind()
    {
        var notices = new FailureNotices();
        notices.Report(FailureKind.PinSaveFailed);

        var text = notices.Report(FailureKind.WindowCloseRefused);

        Assert.False(string.IsNullOrWhiteSpace(text));
    }

    [Fact]
    public void A_new_session_reports_the_same_kind_again()
    {
        var first = new FailureNotices();
        first.Report(FailureKind.PinSaveFailed);

        var second = new FailureNotices();

        Assert.False(string.IsNullOrWhiteSpace(second.Report(FailureKind.PinSaveFailed)));
    }

    [Fact]
    public void Pin_save_failed_message_mentions_pins()
    {
        var text = new FailureNotices().Report(FailureKind.PinSaveFailed);

        Assert.Contains("pin", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Window_close_refused_message_mentions_close_or_admin()
    {
        var text = new FailureNotices().Report(FailureKind.WindowCloseRefused);

        Assert.NotNull(text);
        Assert.True(
            text.Contains("close", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("admin", StringComparison.OrdinalIgnoreCase),
            $"Expected 'close' or 'admin' in: {text}");
    }
}
