using Archeolog.Engine.Agents;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;

namespace Archeolog.Engine.Sessions;

/// <summary>
/// A saved game. It holds causes and not effects: the same settings, seed and choices always lead to the same state, so the state itself
/// does not have to be saved. Choices of bots are here too, so a better bot does not break old games.
/// </summary>
public sealed record GameRecord(GameSettings Settings, int Seed, IReadOnlyList<RecordedChoice> Choices);

/// <param name="Options">How many options there were. It is not needed to repeat the game, but it reveals a record that does not fit the rules.</param>
/// <param name="Index">The chosen option.</param>
public readonly record struct RecordedChoice(int Options, int Index);

/// <summary>The saved game comes from different rules and cannot be continued.</summary>
public sealed class GameRecordException(string message) : Exception(message);

/// <summary>Choices of all players of one game, in the order of the game.</summary>
internal sealed class GameRecorder(IReadOnlyList<RecordedChoice> recorded)
{
    private readonly List<RecordedChoice> _choices = [.. recorded];
    private int _replayed;

    public bool IsReplaying => _replayed < recorded.Count;

    public IReadOnlyList<RecordedChoice> Copy() => [.. _choices];

    public int Replay(Decision decision)
    {
        var choice = recorded[_replayed++];
        if (choice.Options != decision.Options.Count || !decision.HasOption(choice.Index))
            throw new GameRecordException($"Recorded choice {_replayed} does not fit: it was made from {choice.Options} options and now there are {decision.Options.Count}.");
        return choice.Index;
    }

    public void Add(Decision decision, int index) => _choices.Add(new RecordedChoice(decision.Options.Count, index));
}

// A wrapper: it is an agent itself and has another agent inside (the decorator pattern). The engine does not know that it repeats an old game,
// and neither bots nor humans know that they are recorded.
/// <summary>Repeats the recorded choices, then asks the real agent and records what it chooses.</summary>
internal sealed class RecordingAgent(GameRecorder recorder, IPlayerAgent agent) : IPlayerAgent
{
    public async ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken)
    {
        if (recorder.IsReplaying)
            return recorder.Replay(decision);
        var index = await agent.DecideAsync(game, decision, cancellationToken);
        recorder.Add(decision, index);
        return index;
    }
}
