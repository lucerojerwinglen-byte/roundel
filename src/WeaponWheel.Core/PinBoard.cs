using System.Text.Json;

namespace WeaponWheel.Core;

/// <summary>Which app (by exe path, case-insensitive) is pinned to which slice (ADR 0002).</summary>
public sealed class PinBoard
{
    public const int UnpinnableSlice = 7;

    private readonly Dictionary<int, string> _pins;

    /// <summary>A new board each call (boards are mutable).</summary>
    public static PinBoard Empty => new(new Dictionary<int, string>());

    public PinBoard(IReadOnlyDictionary<int, string> pins) => _pins = new Dictionary<int, string>(pins);

    public IReadOnlyDictionary<int, string> Pins => _pins;

    public bool TryPin(int slice, string appKey)
    {
        if (slice < 0 || slice >= SliceLayout.SliceCount || slice == UnpinnableSlice)
            return false;

        foreach (var other in _pins.Where(p => string.Equals(p.Value, appKey, StringComparison.OrdinalIgnoreCase)).Select(p => p.Key).ToList())
            _pins.Remove(other);

        _pins[slice] = appKey;
        return true;
    }

    public void Unpin(int slice) => _pins.Remove(slice);

    public string ToJson() => JsonSerializer.Serialize(_pins.ToDictionary(p => p.Key.ToString(), p => p.Value));

    /// <summary>Throws JsonException on broken or empty text.</summary>
    public static PinBoard FromJson(string json)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
            ?? throw new JsonException("Pin file holds null.");
        var board = Empty;
        foreach (var (k, v) in raw)
        {
            if (!int.TryParse(k, out var slice))
                throw new JsonException($"Pin file has a bad slice number: {k}");
            if (string.IsNullOrWhiteSpace(v))
                throw new JsonException($"Pin file has no app for slice {slice}.");
            if (board._pins.Values.Any(x => string.Equals(x, v, StringComparison.OrdinalIgnoreCase)))
                throw new JsonException($"Pin file pins the same app twice: {v}");
            if (!board.TryPin(slice, v))
                throw new JsonException($"Pin file has a slice that can't be pinned: {slice}");
        }
        return board;
    }
}
