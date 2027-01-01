using Archeolog.Desktop;
using Archeolog.Engine.Agents;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Tests;

/// <summary>Plays through <see cref="IGame"/>, the same way as the screen does: takes news in a loop and answers.</summary>
internal sealed class TestPlayer(IGame game)
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(10);
    private readonly HeuristicAgent _agent = new(new GameRandom(1));
    private int _answered;

    /// <returns>The view with the next question, or the last one when the game is over.</returns>
    public async Task<GameView> NextQuestionAsync()
    {
        using var timeout = new CancellationTokenSource(LongestWait);
        while (true)
        {
            if (game.TakeNews() is { } view && IsInteresting(view))
                return view;
            await Task.Delay(1, timeout.Token);
        }
    }

    private bool IsInteresting(GameView view) => view.WinnerId is not null || view.PendingDecision?.Id > _answered;

    public async Task AnswerAsync(GameView view)
    {
        Decision decision = view.PendingDecision!;
        _answered = decision.Id;
        game.Answer(new Answer(decision.Id, await _agent.DecideAsync(view, decision, CancellationToken.None)));
    }

    /// <returns>The last view of the finished game.</returns>
    public async Task<GameView> PlayToTheEndAsync()
    {
        while (true)
        {
            var view = await NextQuestionAsync();
            if (view.WinnerId is not null)
                return view;
            await AnswerAsync(view);
        }
    }
}
