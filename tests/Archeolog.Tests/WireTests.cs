using System.Text.Json;
using Archeolog.Desktop;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Tests;

/// <summary>
/// Proves that a network can be added without changes in the engine or in the board: two people play one game through <see cref="IGame"/>
/// and everything between them and the game is text, as it would be in a real connection.
/// </summary>
public class WireTests
{
    [Fact]
    public async Task Two_people_can_play_over_a_wire()
    {
        var record = new GameRecord(GameContentLoader.Load().Settings, Seed: 5, []);
        await using var session = new GameSession(record, new HashSet<int> { 0, 1 }, GamePace.Instant);
        await using var first = new RemoteGame(new Server(session, playerId: 0));
        await using var second = new RemoteGame(new Server(session, playerId: 1));
        session.Start();

        var views = await Task.WhenAll(new TestPlayer(first).PlayToTheEndAsync(), new TestPlayer(second).PlayToTheEndAsync());

        Assert.NotNull(views[0].WinnerId);
        Assert.Equal(views[0].WinnerId, views[1].WinnerId);
        Assert.Equal(views[0].History, views[1].History);
    }

    /// <summary>The far end of the wire. It knows who is connected, so nobody can ask for the view of a rival or answer for them.</summary>
    private sealed class Server(GameSession session, int playerId)
    {
        public string GetView() => JsonSerializer.Serialize(session.GetView(playerId));
        public void Answer(string message) => session.TryAnswer(playerId, JsonSerializer.Deserialize<Answer>(message));
    }

    /// <summary>A game on a server as the screen sees it. A real one would get messages from the server instead of asking for them.</summary>
    private sealed class RemoteGame(Server server) : IGame
    {
        private string? _last;

        public GameView? TakeNews()
        {
            var message = server.GetView();
            if (message == _last)
                return null;
            _last = message;
            return JsonSerializer.Deserialize<GameView>(message);
        }

        public void Answer(Answer answer) => server.Answer(JsonSerializer.Serialize(answer));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
