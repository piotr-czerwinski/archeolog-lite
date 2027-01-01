using Archeolog.Engine.Agents;
using Archeolog.Engine.Model;

namespace Archeolog.Engine.Flow;

// The whole game is one async method that awaits every decision. So "where are we in the game" is simply a place in the code, and there is
// no state machine to write: the compiler makes one. A bot answers at once; for a human the await lasts until they click.
/// <summary>Plays one game, asking an agent for every decision.</summary>
public sealed class GameEngine
{
    private readonly GameState _state;
    private readonly IReadOnlyList<IPlayerAgent> _agents;

    /// <param name="agents">One agent for each player.</param>
    public GameEngine(GameState state, IReadOnlyList<IPlayerAgent> agents)
    {
        if (agents.Count != state.Players.Count)
            throw new ArgumentException("There must be one agent for each player.", nameof(agents));
        (_state, _agents) = (state, agents);
    }

    public async Task PlayAsync(CancellationToken cancellationToken = default)
    {
        var context = new GameContext(_state, _agents, cancellationToken);
        var playerTurn = new PlayerTurn(context);
        var predatorTurn = new PredatorTurn(_state);

        while (_state.WinnerId is null)
        {
            _state.Round++;
            foreach (var player in _state.Players)
            {
                await playerTurn.RunAsync(player);
                if (_state.WinnerId is not null)
                    return;
            }
            predatorTurn.Run();
        }
    }
}
