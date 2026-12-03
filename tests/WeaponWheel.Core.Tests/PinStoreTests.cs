using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Pin file I/O (ADR 0002): a broken file must be kept aside, never overwritten by a later Save.
public class PinStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    private string PinPath => Path.Combine(_folder, "pins.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void Load_of_a_missing_file_gives_no_pins_and_no_report()
    {
        var reports = new List<string>();

        var board = PinStore.Load(PinPath, reports.Add);

        Assert.Empty(board.Pins);
        Assert.Empty(reports);
    }

    [Fact]
    public void Save_then_Load_round_trips_the_pins()
    {
        var pins = PinBoard.Empty;
        pins.TryPin(0, "C:\\a.exe");
        pins.TryPin(3, "C:\\b.exe");

        PinStore.Save(pins, PinPath);
        var loaded = PinStore.Load(PinPath, _ => { });

        Assert.Equal(pins.Pins.OrderBy(p => p.Key), loaded.Pins.OrderBy(p => p.Key));
    }

    [Fact]
    public void Save_creates_a_missing_folder()
    {
        PinStore.Save(PinBoard.Empty, PinPath);

        Assert.True(File.Exists(PinPath));
    }

    [Fact]
    public void Load_of_a_broken_file_reports_once_moves_it_to_broken_and_gives_no_pins()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PinPath, "{ not json");
        var reports = new List<string>();

        var board = PinStore.Load(PinPath, reports.Add);

        Assert.Single(reports);
        Assert.Empty(board.Pins);
        Assert.False(File.Exists(PinPath));
        Assert.Equal("{ not json", File.ReadAllText(PinPath + ".broken"));
    }

    [Fact]
    public void Load_of_a_broken_file_overwrites_an_older_broken_copy()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(PinPath + ".broken", "old");
        File.WriteAllText(PinPath, "{ new broken");

        PinStore.Load(PinPath, _ => { });

        Assert.Equal("{ new broken", File.ReadAllText(PinPath + ".broken"));
    }
}
