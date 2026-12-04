namespace WeaponWheel.Core.Tests;

// The Roundel app icon (#30, ADR 0007): one .ico file with every size Windows asks for.
public class AppIconTests
{
    private static string IconPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "WeaponWheel.sln")) &&
               !Directory.Exists(Path.Combine(dir.FullName, "src")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "WeaponWheel", "Assets", "roundel.ico");
    }

    [Fact]
    public void The_icon_file_holds_every_size_Windows_asks_for()
    {
        var bytes = File.ReadAllBytes(IconPath());

        Assert.Equal(0, BitConverter.ToUInt16(bytes, 0)); // reserved
        Assert.Equal(1, BitConverter.ToUInt16(bytes, 2)); // type 1 = icon
        int count = BitConverter.ToUInt16(bytes, 4);

        var sizes = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int width = bytes[6 + i * 16]; // 0 means 256
            sizes.Add(width == 0 ? 256 : width);
        }

        Assert.Equal(new[] { 16, 24, 32, 48, 64, 128, 256 }, sizes.OrderBy(s => s).ToArray());
    }
}
