using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;

namespace Archeolog.Engine.Flow;

/// <summary>The turn of one player: a step or a scan.</summary>
internal sealed class PlayerTurn(GameContext context)
{
    private readonly GameState _state = context.State;

    public async ValueTask RunAsync(Player player)
    {
        switch (await context.AskAsync(player, LegalOptions.For(_state, player)))
        {
            case StepOption step:
                Step(player, _state.Board[step.To]);
                break;
            case ScanOption:
                Scan(player);
                break;
        }
    }

    private void Step(Player player, Tile to)
    {
        if (!to.IsRevealed)
        {
            to.IsRevealed = true;
            _state.Record(new TileRevealed(player.Id, to.Id, to.Terrain));
        }
        if (to.IsMountain)
            return; // the turn is lost, but now everybody knows about the mountain

        player.Tile = to.Id;
        _state.Record(new PawnMoved(player.Id, to.Id));
        if (to.Id != _state.Board.Treasure)
            return;
        _state.WinnerId = player.Id;
        _state.Record(new TreasureFound(player.Id, to.Id));
    }

    private void Scan(Player player)
    {
        player.Add(new Scan(player.Tile, _state.Settings.ReadingAt(player.Tile.DistanceTo(_state.Board.Treasure))));
        _state.Record(new ScanMade(player.Id, player.Tile));
    }
}
