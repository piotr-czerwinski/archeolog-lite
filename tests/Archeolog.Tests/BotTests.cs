using Archeolog.Engine.Agents;
using Archeolog.Engine.Flow;
using Archeolog.Engine.Model;

namespace Archeolog.Tests;

public class BotTests
{
    [Theory]
    [InlineData(true, 50)]
    [InlineData(false, 10)] // random moves may need thousands of rounds
    public async Task Bots_always_finish_the_game(bool isSensible, int games)
    {
        for (var seed = 0; seed < games; seed++)
        {
            var state = new GameState(GameContentLoader.Load().Settings, seed);
            var random = new GameRandom(~seed);
            IPlayerAgent agent = isSensible ? new HeuristicAgent(random) : new RandomAgent(random);
            await new GameEngine(state, [agent, agent]).PlayAsync();
            Assert.NotNull(state.WinnerId);
        }
    }
}
