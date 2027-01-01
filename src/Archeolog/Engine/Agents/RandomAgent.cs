using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Engine.Agents;

/// <summary>Chooses at random. Useful for checking that the engine survives unusual play.</summary>
public sealed class RandomAgent(GameRandom random) : IPlayerAgent
{
    public ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken) =>
        ValueTask.FromResult(random.Next(decision.Options.Count));
}
