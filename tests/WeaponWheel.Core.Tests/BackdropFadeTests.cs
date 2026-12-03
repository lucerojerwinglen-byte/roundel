using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class BackdropFadeTests
{
    private const double Precision = 1e-9;

    [Fact]
    public void Opening_starts_fully_clear()
    {
        Assert.Equal(0.0, BackdropFade.Opacity(0, opening: true), Precision);
    }

    [Fact]
    public void Opening_reaches_the_dim_opacity_after_the_duration()
    {
        Assert.Equal(BackdropFade.DimOpacity, BackdropFade.Opacity(BackdropFade.DurationMs, opening: true), Precision);
    }

    [Fact]
    public void Opening_stays_at_the_dim_opacity_after_the_duration()
    {
        Assert.Equal(BackdropFade.DimOpacity, BackdropFade.Opacity(BackdropFade.DurationMs * 5, opening: true), Precision);
    }

    [Fact]
    public void Negative_elapsed_time_is_treated_as_the_start()
    {
        Assert.Equal(0.0, BackdropFade.Opacity(-50, opening: true), Precision);
    }

    [Fact]
    public void Opening_at_half_time_is_eased_out_above_the_linear_value()
    {
        var half = BackdropFade.Opacity(BackdropFade.DurationMs / 2, opening: true);
        Assert.Equal(0.375, half, Precision);
        Assert.True(half > 0.25);
    }

    [Fact]
    public void Closing_starts_at_the_dim_opacity()
    {
        Assert.Equal(BackdropFade.DimOpacity, BackdropFade.Opacity(0, opening: false), Precision);
    }

    [Fact]
    public void Closing_ends_fully_clear_after_the_duration()
    {
        Assert.Equal(0.0, BackdropFade.Opacity(BackdropFade.DurationMs, opening: false), Precision);
        Assert.Equal(0.0, BackdropFade.Opacity(BackdropFade.DurationMs * 5, opening: false), Precision);
    }

    [Fact]
    public void Closing_at_half_time_mirrors_opening()
    {
        Assert.Equal(0.125, BackdropFade.Opacity(BackdropFade.DurationMs / 2, opening: false), Precision);
    }
}
