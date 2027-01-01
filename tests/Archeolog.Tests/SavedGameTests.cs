using System.Text.Json;
using Archeolog.Desktop;
using Archeolog.Engine.Model;
using Archeolog.Engine.Sessions;

namespace Archeolog.Tests;

public sealed class SavedGameTests : IDisposable
{
    private static readonly GameContent Content = GameContentLoader.Load() with { Pace = GamePace.Instant };
    private readonly string _directory = Directory.CreateTempSubdirectory("archeolog-lite-").FullName;

    private SavedGameFile SavedGame => new(Path.Combine(_directory, "game.json"));

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    /// <summary>
    /// A whole game recorded once and replayed after every change. When it fails, the rules or the order of options have changed and saved games
    /// of players are broken too. If that was the plan, save the new story in place of the old one.
    /// </summary>
    [Fact]
    public async Task The_sample_game_always_goes_the_same_way()
    {
        var record = JsonSerializer.Deserialize<GameRecord>(await File.ReadAllTextAsync("Samples/game.json"))!;
        await using var session = new GameSession(record, new HashSet<int>(), GamePace.Instant);
        session.Start();
        await session.Completion;

        Assert.Equal(await File.ReadAllLinesAsync("Samples/story.txt"), session.GetView(0).History.Select(e => $"{e}"));
    }

    [Fact]
    public async Task A_closed_game_continues_from_the_same_place()
    {
        GameView before;
        await using (var game = LocalGame.Continue(Content, SavedGame))
        {
            var player = new TestPlayer(game);
            await player.AnswerAsync(await player.NextQuestionAsync());
            await player.AnswerAsync(await player.NextQuestionAsync());
            before = await player.NextQuestionAsync();
        }
        await using var continued = LocalGame.Continue(Content, SavedGame);
        var after = await new TestPlayer(continued).NextQuestionAsync();

        Assert.Equal(3, after.Round);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(after));
    }

    [Fact]
    public async Task A_finished_game_is_not_continued()
    {
        await using var game = LocalGame.Continue(Content, SavedGame);
        await new TestPlayer(game).PlayToTheEndAsync();
        Assert.Null(SavedGame.Load(Content.Settings));
    }

    [Fact]
    public async Task A_saved_game_that_does_not_fit_the_rules_gives_way_to_a_new_one()
    {
        SavedGame.Save(new GameRecord(Content.Settings, Seed: 1, [new RecordedChoice(Options: 99, Index: 0)]));
        await using var game = LocalGame.Continue(Content, SavedGame);
        Assert.Equal(1, (await new TestPlayer(game).NextQuestionAsync()).Round);
    }

    [Fact]
    public void A_file_held_by_another_program_does_not_stop_the_game()
    {
        SavedGame.Save(new GameRecord(Content.Settings, Seed: 1, []));
        using var held = new FileStream(Path.Combine(_directory, "game.json"), FileMode.Open, FileAccess.Read, FileShare.None);
        SavedGame.Save(new GameRecord(Content.Settings, Seed: 2, []));
    }

    [Fact]
    public void A_damaged_file_or_other_settings_mean_a_new_game()
    {
        SavedGame.Save(new GameRecord(Content.Settings with { Mountains = 1 }, Seed: 1, []));
        Assert.Null(SavedGame.Load(Content.Settings));
        File.WriteAllText(Path.Combine(_directory, "game.json"), "{ \"Seed\":");
        Assert.Null(SavedGame.Load(Content.Settings));
    }
}
