using Archeolog.Engine.Agents;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Engine.Flow;

/// <summary>What the turns of a game share: the state and the way to ask a player.</summary>
internal sealed class GameContext(GameState state, IReadOnlyList<IPlayerAgent> agents, CancellationToken cancellationToken)
{
    private int _lastDecisionId;

    public GameState State => state;

    public async ValueTask<DecisionOption> AskAsync(Player player, IReadOnlyList<DecisionOption> options)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var decision = new Decision(++_lastDecisionId, player.Id, options);
        // The agent gets a view and not the state, so a bot cannot see more than a person
        var index = await agents[player.Id].DecideAsync(GameView.Create(state, player.Id, decision), decision, cancellationToken);
        return decision.HasOption(index)
            ? options[index]
            : throw new InvalidOperationException($"The agent of player {player.Id} chose option {index} of {options.Count}.");
    }
}
