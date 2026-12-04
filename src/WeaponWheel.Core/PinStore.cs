namespace WeaponWheel.Core;

/// <summary>Reads and writes the pin file (ADR 0002).</summary>
public static class PinStore
{
    /// <summary>Missing file: empty board, no report. Broken or invalid file: report once, move it to path + ".broken"
    /// (overwriting an older copy) so a later Save can't destroy it, and return an empty board.</summary>
    public static PinBoard Load(string path, Action<string> report)
    {
        if (!File.Exists(path)) return PinBoard.Empty;
        try
        {
            return PinBoard.FromJson(File.ReadAllText(path));
        }
        catch (System.Text.Json.JsonException ex)
        {
            var parseMessage = $"Could not read the pin file '{path}': {ex.Message} ";
            // shortcut: a locked/unmovable broken pin file stops start-up; upgrade = start with saving disabled once the tray can show the error.
            try
            {
                File.Move(path, path + ".broken", overwrite: true);
            }
            catch (Exception moveEx) when (moveEx is IOException or UnauthorizedAccessException)
            {
                report(parseMessage);
                throw new IOException($"Pin file '{path}' is broken and could not be set aside; not starting so it isn't overwritten.", moveEx);
            }
            report(parseMessage + $"Kept as '{path}.broken'. Starting with no pins.");
            return PinBoard.Empty;
        }
    }

    /// <summary>Writes the board, creating the folder if needed.</summary>
    public static void Save(PinBoard pins, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, pins.ToJson());
    }
}
