using Archeolog.Engine.Flow;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;

namespace Archeolog.Tests;

public class RulesTests
{
    [Fact]
    public async Task A_step_moves_the_pawn_and_reveals_the_tile()
    {
        var state = TestGame.Create();
        await state.ActAsync(0, new StepOption(new TileId(-2, 0)));

        Assert.Equal(new TileId(-2, 0), state.Players[0].Tile);
        Assert.True(state.Board[new TileId(-2, 0)].IsRevealed);
    }

    [Fact]
    public async Task Mountains_stop_the_pawn_but_everybody_sees_them()
    {
        var state = new GameState(TestGame.Settings with { Mountains = 12 }, seed: 1);
        var mountain = state.Board.Tiles.First(t => t.IsMountain);
        state.Players[0].Tile = mountain.Id.Neighbors().First(state.Board.IsPassable);
        var before = state.Players[0].Tile;
        await state.ActAsync(0, new StepOption(mountain.Id));

        Assert.Equal(before, state.Players[0].Tile);
        Assert.Equal(Terrain.Mountains, mountain.Terrain);
        Assert.DoesNotContain(new StepOption(mountain.Id), LegalOptions.For(state, state.Players[0]));
    }

    [Theory]
    [InlineData(1, Reading.Hot)]
    [InlineData(2, Reading.Warm)]
    [InlineData(3, Reading.Warm)]
    [InlineData(4, Reading.Cold)]
    public async Task A_scan_tells_how_far_the_treasure_is(int distance, Reading expected)
    {
        var state = TestGame.Create(treasure: new TileId(-3 + distance, 0));
        await state.ActAsync(0, new ScanOption());
        Assert.Equal(new Scan(new TileId(-3, 0), expected), Assert.Single(state.Players[0].Scans));
    }

    [Fact]
    public async Task Who_enters_the_treasure_wins()
    {
        var state = TestGame.Create(treasure: new TileId(2, 0));
        await state.ActAsync(1, new StepOption(new TileId(2, 0)));
        Assert.Equal(1, state.WinnerId);
    }

    [Fact]
    public void Nobody_can_step_on_the_predator_or_off_the_board()
    {
        var state = TestGame.Create();
        state.Predator = new TileId(-2, 0);
        Assert.Equal([new StepOption(new TileId(-3, 1)), new StepOption(new TileId(-2, -1)), new ScanOption()], LegalOptions.For(state, state.Players[0]));
    }

    [Fact]
    public void The_predator_goes_towards_the_nearest_explorer_and_sends_them_back()
    {
        var state = TestGame.Create();
        state.Predator = new TileId(0, 0);
        state.Players[0].Tile = new TileId(-2, 0);
        var predatorTurn = new PredatorTurn(state);

        predatorTurn.Run();
        Assert.Equal(new TileId(-1, 0), state.Predator);
        predatorTurn.Run();
        Assert.Equal(new PawnCaught(0, new TileId(-2, 0)), Assert.Single(state.History.OfType<PawnCaught>()));
        Assert.Equal(state.Players[0].Start, state.Players[0].Tile);
    }

    [Theory]
    [InlineData(3, 0, 0, 0)] // the rival is in the camp
    [InlineData(0, 0, -2, 0)] // the rival stands in the lair
    public void After_an_attack_the_predator_goes_back_to_its_lair_if_nobody_is_there(int rivalQ, int rivalR, int expectedQ, int expectedR)
    {
        var state = TestGame.Create();
        state.Players[0].Tile = new TileId(-2, 0);
        state.Players[1].Tile = new TileId(rivalQ, rivalR);
        state.Predator = new TileId(-2, 1);
        new PredatorTurn(state).Run();
        Assert.Equal(new TileId(expectedQ, expectedR), state.Predator);
    }

    [Fact]
    public void Camps_are_safe()
    {
        var state = TestGame.Create();
        state.Predator = new TileId(-2, 0);
        new PredatorTurn(state).Run();
        Assert.Equal(new TileId(-2, 0), state.Predator);
    }

    [Fact]
    public void Every_board_is_fair()
    {
        var settings = GameContentLoader.Load().Settings;
        for (var seed = 0; seed < 200; seed++)
        {
            var board = new GameState(settings, seed).Board;
            var ways = board.Starts.Select(start => Routes.StepsFrom(start, board.IsPassable)[board.Treasure]).ToArray();
            Assert.InRange(ways[0] - ways[1], -1, 1);
            Assert.True(Board.CanHoldTreasure(board.Treasure, settings));
            Assert.Equal(settings.Mountains, board.Tiles.Count(t => t.IsMountain));
        }
    }
}
