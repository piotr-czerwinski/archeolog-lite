using Archeolog.Engine.Model;

namespace Archeolog.Engine.Flow;

/// <summary>
/// After every round the predator goes one step towards the nearest explorer.
/// Camps, where explorers start, are safe. It neither enters them nor hunts anybody who is there.
/// </summary>
internal sealed class PredatorTurn(GameState state)
{
    public void Run()
    {
        Player[] outside = [.. state.Players.Where(p => !state.Board.Starts.Contains(p.Tile))];
        if (outside.Length == 0)
            return;

        // The predator knows its planet, so it also walks over hidden tiles and never runs into a mountain
        var fromPredator = Routes.StepsFrom(state.Predator, state.Board.IsOpenToPredator);
        var nearest = outside.Min(p => fromPredator[p.Tile]);
        var prey = state.Random.Pick([.. outside.Where(p => fromPredator[p.Tile] == nearest)]);
        var toPrey = Routes.StepsFrom(prey.Tile, state.Board.IsOpenToPredator);
        state.Predator = state.Random.Pick([.. state.Predator.Neighbors().Where(t => state.Board.IsOpenToPredator(t) && toPrey[t] == nearest - 1)]);
        state.Record(new PredatorMoved(state.Predator));
        CatchPawns();
    }

    private void CatchPawns()
    {
        Player[] caught = [.. state.Players.Where(p => p.Tile == state.Predator)];
        foreach (var player in caught)
        {
            player.Tile = player.Start;
            state.Record(new PawnCaught(player.Id, state.Predator));
        }
        if (caught.Length > 0)
            ReturnToLair();
    }

    /// <summary>Without it the predator would wait next to the camp and catch the same explorer again and again.</summary>
    private void ReturnToLair()
    {
        if (state.Players.Any(p => p.Tile == Board.Lair))
            return; // the rival stands there, and it would be unfair to catch them out of turn
        state.Predator = Board.Lair;
        state.Record(new PredatorMoved(state.Predator));
    }
}
