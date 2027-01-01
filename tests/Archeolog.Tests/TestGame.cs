using Archeolog.Engine.Agents;
using Archeolog.Engine.Flow;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Tests;

/// <summary>Builds situations for tests.</summary>
internal static class TestGame
{
    /// <summary>Own numbers, so that tuning game.json does not break tests of the rules.</summary>
    public static GameSettings Settings { get; } = new() { Radius = 3, Mountains = 0, TreasureDistance = 3, HotUpTo = 1, WarmUpTo = 3 };

    /// <summary>A board without mountains, with the treasure in a known place and the predator out of the way.</summary>
    public static GameState Create(TileId? treasure = null)
    {
        var state = new GameState(Settings, seed: 1);
        state.Board.Treasure = treasure ?? new TileId(0, 3);
        state.Predator = new TileId(0, -3);
        return state;
    }

    /// <summary>Plays one turn of the player.</summary>
    public static async Task ActAsync(this GameState state, int player, DecisionOption option)
    {
        var agents = state.Players.Select(_ => new ScriptedAgent(option)).ToArray();
        await new PlayerTurn(new GameContext(state, agents, CancellationToken.None)).RunAsync(state.Players[player]);
    }

    private sealed class ScriptedAgent(DecisionOption option) : IPlayerAgent
    {
        public ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken) =>
            ValueTask.FromResult(decision.AnswerWith(option)?.Option ?? throw new InvalidOperationException($"{option} is not allowed."));
    }
}
