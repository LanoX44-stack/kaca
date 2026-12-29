using Kaca.Core.Game;

namespace Kaca.Tests;

public sealed class CollisionRulesTests
{
    [Fact]
    public void IsOutside_PrepoznaMeje()
    {
        var definition = TestLevels.Definition(width: 10, height: 8);

        Assert.True(CollisionRules.IsOutside(new Position(-1, 0), definition));
        Assert.True(CollisionRules.IsOutside(new Position(0, -1), definition));
        Assert.True(CollisionRules.IsOutside(new Position(10, 0), definition));
        Assert.True(CollisionRules.IsOutside(new Position(0, 8), definition));
        Assert.False(CollisionRules.IsOutside(new Position(0, 0), definition));
        Assert.False(CollisionRules.IsOutside(new Position(9, 7), definition));
    }

    [Fact]
    public void WrapIfNeeded_PreslikaSamoPriOvijanju()
    {
        var wrap = TestLevels.Definition(width: 10, height: 10, edge: Core.Levels.EdgeBehavior.Wrap);
        var solid = TestLevels.Definition(width: 10, height: 10, edge: Core.Levels.EdgeBehavior.Solid);

        Assert.Equal(new Position(0, 5), CollisionRules.WrapIfNeeded(new Position(10, 5), wrap));
        Assert.Equal(new Position(9, 0), CollisionRules.WrapIfNeeded(new Position(-1, 10), wrap));
        Assert.Equal(new Position(10, 5), CollisionRules.WrapIfNeeded(new Position(10, 5), solid));
    }

    [Fact]
    public void OccupiesSnake_UpoStevaRepKiSeUmika()
    {
        var snake = new[] { new Position(1, 1), new Position(0, 1), new Position(0, 0) };

        Assert.True(CollisionRules.OccupiesSnake(new Position(1, 1), snake, tailMoves: true));
        Assert.True(CollisionRules.OccupiesSnake(new Position(0, 1), snake, tailMoves: true));
        Assert.False(CollisionRules.OccupiesSnake(new Position(0, 0), snake, tailMoves: true));
        Assert.True(CollisionRules.OccupiesSnake(new Position(0, 0), snake, tailMoves: false));
    }

    [Fact]
    public void CheckMove_VrnePravilenVzrok()
    {
        var definition = TestLevels.Definition(width: 5, height: 5, edge: Core.Levels.EdgeBehavior.Solid);
        var layout = new Core.Levels.LevelLayout { Rocks = [new Position(2, 2)] };
        var snake = new[] { new Position(1, 1), new Position(0, 1), new Position(0, 0) };

        Assert.Equal(DeathCause.Wall, CollisionRules.CheckMove(new Position(-1, 1), definition, layout, snake, true));
        Assert.Equal(DeathCause.Rock, CollisionRules.CheckMove(new Position(2, 2), definition, layout, snake, true));
        Assert.Equal(DeathCause.Self, CollisionRules.CheckMove(new Position(1, 1), definition, layout, snake, true));
        Assert.Equal(DeathCause.None, CollisionRules.CheckMove(new Position(1, 2), definition, layout, snake, true));
        Assert.Equal(DeathCause.None, CollisionRules.CheckMove(new Position(0, 0), definition, layout, snake, true));
        Assert.Equal(DeathCause.Self, CollisionRules.CheckMove(new Position(0, 0), definition, layout, snake, false));
    }
}
