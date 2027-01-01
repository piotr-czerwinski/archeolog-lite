using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Engine.Agents;

/// <summary>
/// A simple bot. It crosses out tiles where the treasure cannot be, scans while many are left, and then walks to the nearest one,
/// keeping away from the predator.
/// </summary>
public sealed class HeuristicAgent(GameRandom random) : IPlayerAgent
{
    /// <summary>With so few places left it is quicker to go and look than to scan again.</summary>
    private const int FewPlaces = 3;

    public ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken) =>
        ValueTask.FromResult(decision.AnswerWith(Choose(game, decision))!.Value.Option);

    private DecisionOption Choose(GameView game, Decision decision)
    {
        var me = game.Players[decision.PlayerId].Tile;
        var places = PlacesForTreasure(game);
        StepOption[] steps = [.. decision.Options.OfType<StepOption>()];
        if (steps.Length == 0 || IsScanUseful(game, me, places))
            return new ScanOption();

        // First safety, then the shortest way. Equally good steps are drawn, so that the bot does not walk in circles.
        var best = steps
            .GroupBy(s => (IsRisky: IsInDanger(game, s.To) && !places.Contains(s.To), Way: StepsToNearest(game, s.To, places)))
            .MinBy(g => g.Key)!;
        return random.Pick([.. best]);
    }

    private static bool IsScanUseful(GameView game, TileId me, HashSet<TileId> places) =>
        places.Count > FewPlaces && !IsInDanger(game, me) && WouldTellSomething(game, me, places);

    /// <summary>All tiles that agree with everything this player has seen.</summary>
    private static HashSet<TileId> PlacesForTreasure(GameView game) =>
    [
        .. game.Tiles
            .Where(t => t.Terrain == Terrain.Unknown && Board.CanHoldTreasure(t.Id, game.Settings)) // on a revealed tile somebody would have found it
            .Where(t => game.Scans.All(s => game.Settings.ReadingAt(s.Tile.DistanceTo(t.Id)) == s.Reading))
            .Select(t => t.Id),
    ];

    /// <summary>A scan is useless when it would say the same for every place that is left.</summary>
    private static bool WouldTellSomething(GameView game, TileId me, IEnumerable<TileId> places) =>
        places.Select(p => game.Settings.ReadingAt(me.DistanceTo(p))).Distinct().Count() > 1;

    /// <summary>The predator may come here in its next step.</summary>
    private static bool IsInDanger(GameView game, TileId tile) => tile.DistanceTo(game.Predator) <= 1;

    private static int StepsToNearest(GameView game, TileId from, HashSet<TileId> places)
    {
        var steps = Routes.StepsFrom(from, id => game.Tiles.Any(t => t.Id == id && t.Terrain != Terrain.Mountains));
        return places.Where(steps.ContainsKey).Select(p => steps[p]).DefaultIfEmpty(int.MaxValue).Min();
    }
}
