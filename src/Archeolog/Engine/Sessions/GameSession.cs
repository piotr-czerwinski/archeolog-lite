using Archeolog.Engine.Agents;
using Archeolog.Engine.Flow;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;

namespace Archeolog.Engine.Sessions;

/// <summary>A running game. People look at it with <see cref="GetView"/> and answer with <see cref="TryAnswer"/>, from any thread.</summary>
public sealed class GameSession : IAsyncDisposable
{
    // Threads: the engine runs on its own task and is the only one that changes the state. Screens never touch the state, they read
    // a ready snapshot. The lock guards only the exchange of the snapshot and of the awaited answer.
    private readonly Lock _lock = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly GameState _state;
    private readonly GameEngine _engine;
    private readonly GameRecorder _recorder;
    private readonly GamePace _pace;
    private readonly int _seed;
    /// <summary>Pictures of events since the last decision. The engine has already played them, but nobody has seen them yet.</summary>
    private readonly List<Snapshot> _unseen = [];
    private Snapshot _snapshot;
    private TaskCompletionSource<int>? _answer;
    private Task _completion = Task.CompletedTask;

    /// <param name="record">A game to continue. A new game is simply a record without choices.</param>
    /// <param name="humanSeats">Players who answer with <see cref="TryAnswer"/>; bots play for the others.</param>
    public GameSession(GameRecord record, IReadOnlySet<int> humanSeats, GamePace pace)
    {
        (_seed, _pace) = (record.Seed, pace);
        _recorder = new GameRecorder(record.Choices);
        _state = new GameState(record.Settings, record.Seed);
        _state.Recorded += KeepForShowing;
        // Bots have their own random numbers, so their thinking does not change what the predator does
        var random = new GameRandom(~record.Seed);
        _engine = new GameEngine(_state, [.. _state.Players.Select(p => new RecordingAgent(_recorder, CreateAgent(p.Id)))]);
        _snapshot = CreateSnapshot(null);

        IPlayerAgent CreateAgent(int playerId) => humanSeats.Contains(playerId) ? new HumanAgent(this) : new PacedAgent(this, new HeuristicAgent(random));
    }

    /// <summary>Ends with the game; fails when the game could not be finished.</summary>
    public Task Completion => _completion;

    /// <summary>Raised on a background thread when there is a new view.</summary>
    public event Action? Changed;

    public void Start() => _completion = Task.Run(RunAsync);

    public GameView GetView(int playerId)
    {
        lock (_lock)
            return _snapshot.Views[playerId];
    }

    /// <summary>The game so far, for saving.</summary>
    public GameRecord GetRecord()
    {
        lock (_lock)
            return new GameRecord(_state.Settings, _seed, _snapshot.Choices);
    }

    /// <returns>False when the answer is late, comes from the wrong player or is not one of the options. Then nothing happens.</returns>
    public bool TryAnswer(int playerId, Answer answer)
    {
        lock (_lock)
        {
            if (_answer is null || _snapshot.Pending is not { } decision)
                return false;
            if ((decision.PlayerId, decision.Id) != (playerId, answer.DecisionId) || !decision.HasOption(answer.Option))
                return false;
            var isAccepted = _answer.TrySetResult(answer.Option);
            _answer = null;
            return isAccepted;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _completion.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    private async Task RunAsync()
    {
        await _engine.PlayAsync(_stop.Token);
        await ShowEventsAsync();
        Show(CreateSnapshot(null), null);
    }

    private Snapshot CreateSnapshot(Decision? pending) =>
        new(pending, [.. _state.Players.Select(p => GameView.Create(_state, p.Id, pending))], _recorder.Copy());

    private void Show(Snapshot snapshot, TaskCompletionSource<int>? answer)
    {
        lock (_lock)
            (_snapshot, _answer) = (snapshot, answer);
        Changed?.Invoke();
    }

    private void KeepForShowing()
    {
        // A continued game is replayed without showing anything
        if (!_recorder.IsReplaying)
            _unseen.Add(CreateSnapshot(null));
    }

    /// <summary>Shows one by one what the engine has played in a moment.</summary>
    private async Task ShowEventsAsync()
    {
        foreach (var snapshot in _unseen)
        {
            Show(snapshot, null);
            await Task.Delay(_pace.Event, _stop.Token);
        }
        _unseen.Clear();
    }

    /// <param name="Choices">The game up to this moment.</param>
    private sealed record Snapshot(Decision? Pending, IReadOnlyList<GameView> Views, IReadOnlyList<RecordedChoice> Choices);

    /// <summary>Publishes the question and waits until somebody calls <see cref="TryAnswer"/>.</summary>
    private sealed class HumanAgent(GameSession session) : IPlayerAgent
    {
        public async ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken)
        {
            await session.ShowEventsAsync();
            // RunContinuationsAsynchronously: otherwise the game would go on inside TryAnswer, on the thread of the caller and under the lock
            var answer = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            session.Show(session.CreateSnapshot(decision), answer);
            return await answer.Task.WaitAsync(cancellationToken);
        }
    }

    /// <summary>Gives people time to see what has happened before the bot moves.</summary>
    private sealed class PacedAgent(GameSession session, IPlayerAgent bot) : IPlayerAgent
    {
        public async ValueTask<int> DecideAsync(GameView game, Decision decision, CancellationToken cancellationToken)
        {
            await session.ShowEventsAsync();
            await Task.Delay(session._pace.BotDecision, cancellationToken);
            return await bot.DecideAsync(game, decision, cancellationToken);
        }
    }
}
