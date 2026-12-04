using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class SliceLookTests
{
    [Fact]
    public void Aimed_slice_icon_is_54()
    {
        Assert.Equal(54, SliceLook.IconSize(aimed: true));
    }

    [Fact]
    public void Unaimed_slice_icon_is_46()
    {
        Assert.Equal(46, SliceLook.IconSize(aimed: false));
    }
}
