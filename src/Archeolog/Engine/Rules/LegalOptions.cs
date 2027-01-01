using Archeolog.Engine.Model;

namespace Archeolog.Engine.Rules;

// The rules list what is allowed instead of checking what a player sends. The same list lights up tiles on the screen and is what the bot
// chooses from, and a forbidden move cannot even be expressed: an answer is only a number of a position on this list.
/// <summary>Lists everything that a player may do now.</summary>
public static class LegalOptions
{
    /// <summary>The order matters: a saved game stores positions on this list.</summary>
    public static IReadOnlyList<DecisionOption> For(GameState state, Player player) =>
    [
        .. player.Tile.Neighbors().Where(to => CanTry(state, to)).Select(to => new StepOption(to)),
        new ScanOption(), // always possible, so there is always something to do
    ];

    /// <summary>A hidden tile may turn out to be a mountain, and the player finds out only by going there.</summary>
    private static bool CanTry(GameState state, TileId to) =>
        state.Board.Contains(to) && state.Board[to].Terrain != Terrain.Mountains && to != state.Predator;
}
