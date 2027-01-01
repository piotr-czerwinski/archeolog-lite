using System.Text.Json;
using Archeolog.Engine.Model;
using Archeolog.Engine.Sessions;

namespace Archeolog.Tests;

/// <summary>A view must not contain what the player cannot know. Bots get the same view, so they cannot cheat either.</summary>
public class FairPlayTests
{
    [Fact]
    public void A_view_does_not_depend_on_what_is_hidden()
    {
        // Two different planets, on which nobody has seen anything yet
        var settings = GameContentLoader.Load().Settings;
        var (one, other) = (new GameState(settings, seed: 1), new GameState(settings, seed: 2));
        Assert.NotEqual(one.Board.Treasure, other.Board.Treasure);
        Assert.Equal(Describe(one, 0), Describe(other, 0));
    }

    [Fact]
    public void The_result_of_a_scan_is_a_secret()
    {
        var (one, other) = (TestGame.Create(), TestGame.Create());
        one.Players[0].Add(new Scan(new TileId(-3, 0), Reading.Hot));
        other.Players[0].Add(new Scan(new TileId(-3, 0), Reading.Cold));
        Assert.Equal(Describe(one, 1), Describe(other, 1));
        Assert.NotEqual(Describe(one, 0), Describe(other, 0));
    }

    private static string Describe(GameState state, int viewer) => JsonSerializer.Serialize(GameView.Create(state, viewer, null));
}
