using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Engine.Agents;

// This is the only way the engine talks to the outside world. A human, a bot, a replay and a test are all just implementations of it.
/// <summary>Makes decisions for a player: a bot answers at once, a human when they click.</summary>
public interface IPlayerAgent
{
    // A bot gets exactly what a person gets, so it cannot cheat. Making a view copies all tiles for every decision. That would be too slow
    // for a program that plays thousands of games in a row, e.g. to train a bot; it would need a window on the state that copies nothing.
    /// <returns>Index of the chosen option in <see cref="Decision.Options"/>.</returns>
    ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken);
}
