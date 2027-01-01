using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Desktop;

/// <summary>A game against a bot on this computer. It saves itself after every change.</summary>
internal sealed class LocalGame : IGame
{
    private const int Viewer = 0;
    private readonly GameContent _content;
    private readonly SavedGameFile _file;
    private GameSession _session;
    private volatile bool _hasNews;
    private bool _isBroken;

    private LocalGame(GameContent content, SavedGameFile file, GameRecord record)
    {
        (_content, _file) = (content, file);
        _session = Start(record);
    }

    /// <summary>Continues the saved game, or begins a new one when there is none.</summary>
    public static LocalGame Continue(GameContent content, SavedGameFile file) => new(content, file, file.Load(content.Settings) ?? NewRecord(content));

    public static LocalGame New(GameContent content, SavedGameFile file) => new(content, file, NewRecord(content));

    // The only real chance in the game: everything else follows from this number
    private static GameRecord NewRecord(GameContent content) => new(content.Settings, Random.Shared.Next(), []);

    private GameSession Start(GameRecord record)
    {
        var session = new GameSession(record, new HashSet<int> { Viewer }, _content.Pace);
        session.Changed += () => _hasNews = true;
        session.Start();
        return session;
    }

    public GameView? TakeNews()
    {
        if (_session.Completion.Exception is { InnerException: { } problem })
            Recover(problem);
        if (!_hasNews)
            return null;
        _hasNews = false;
        var view = _session.GetView(Viewer);
        if (view.WinnerId is null)
            _file.Save(_session.GetRecord());
        else
            _file.Delete(); // a finished game is not continued, the next start is a new one
        return view;
    }

    private void Recover(Exception problem)
    {
        if (_isBroken)
            return;
        // Without it an error on the thread of the engine would be lost, and the game would just stand still
        _isBroken = problem is not GameRecordException;
        if (_isBroken)
            throw new InvalidOperationException("The game has stopped because of an error.", problem);
        _session = Start(NewRecord(_content)); // the rules have changed since the game was saved
    }

    // An answer to an old question, e.g. after a double click, is ignored by the session, so nothing has to be checked here
    public void Answer(Answer answer) => _session.TryAnswer(Viewer, answer);

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
