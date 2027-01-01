using System.Text.Json;
using Archeolog.Engine.Model;
using Archeolog.Engine.Sessions;

namespace Archeolog.Desktop;

/// <summary>The only saved game of this computer.</summary>
internal sealed class SavedGameFile(string path)
{
    public static string UsualPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Archeolog Lite", "game.json");

    /// <returns>Null when there is nothing to continue with these settings.</returns>
    public GameRecord? Load(GameSettings settings)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            var record = JsonSerializer.Deserialize<GameRecord>(File.ReadAllText(path));
            return record?.Settings == settings ? record : null;
        }
        catch (JsonException)
        {
            return null; // a damaged file is not worth a crash at the start
        }
    }

    public void Save(GameRecord record)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // First a new file and then a swap, so that a power cut in the middle of writing cannot damage the old one
            File.WriteAllText(path + ".new", JsonSerializer.Serialize(record));
            File.Move(path + ".new", path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The disk is full or another program holds the file. The game can go on, and the next move will be saved together with this one.
        }
    }

    public void Delete() => File.Delete(path);
}
