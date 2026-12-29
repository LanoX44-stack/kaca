using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Tests;

public sealed class LevelValidatorTests
{
    [Fact]
    public void PremaloSkal_VrneRockCountMismatch()
    {
        var definition = LevelCatalog.Get(2);
        var layout = LevelBuilder.Build(definition);
        var missing = layout with { Rocks = layout.Rocks.Remove(layout.Rocks.First()) };

        var result = LevelValidator.Validate(definition, missing);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.RockCountMismatch, result.Error.Code);
    }

    [Fact]
    public void SkalaVZacetnemObmocju_VrneStartAreaBlocked()
    {
        var definition = LevelCatalog.Get(2);
        var layout = LevelBuilder.Build(definition);
        var rock = layout.Rocks.First();
        var center = new Position(definition.Width / 2, definition.Height / 2);
        var moved = layout with { Rocks = layout.Rocks.Remove(rock).Add(center) };

        var result = LevelValidator.Validate(definition, moved);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.StartAreaBlocked, result.Error.Code);
    }

    [Fact]
    public void ZankaStrazarjaNaZidu_VrneGuardLoopOnWall()
    {
        var definition = LevelCatalog.Get(8);
        var layout = LevelBuilder.Build(definition);
        var wall = layout.Rocks.First();
        var cells = layout.GuardLoops[0].Cells.SetItem(0, wall);
        var loops = layout.GuardLoops.SetItem(0, new GuardLoop("A", cells));
        var broken = layout with { GuardLoops = loops };

        var result = LevelValidator.Validate(definition, broken);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.GuardLoopOnWall, result.Error.Code);
    }

    [Fact]
    public void NedosegljivoPolje_VrneUnreachableCells()
    {
        var definition = new LevelDefinition(
            Number: 1,
            Id: "level-test",
            Name: "Test",
            Width: 12,
            Height: 12,
            SpeedHz: 4,
            ApplesToWin: 5,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 12),
            LayoutSeed: 1);
        var barrier = Enumerable.Range(0, 12).Select(y => new Position(9, y)).ToImmutableHashSet();
        var layout = new LevelLayout
        {
            StartSnake = LevelBuilder.CreateStartSnake(definition),
            Rocks = barrier,
        };

        var result = LevelValidator.Validate(definition, layout);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.UnreachableCells, result.Error.Code);
    }

    [Fact]
    public void PremaloPoljZaJabolko_VrneNotEnoughFoodFields()
    {
        var definition = LevelCatalog.Get(1);
        var snake = LevelBuilder.CreateStartSnake(definition);
        var all = new List<Position>();
        for (var y = 0; y < definition.Height; y++)
        {
            for (var x = 0; x < definition.Width; x++)
            {
                all.Add(new Position(x, y));
            }
        }

        var allowed = all
            .Where(p => !snake.Contains(p))
            .Take(LevelValidator.MinimumFoodFields - 1)
            .ToHashSet();
        var foodBlocked = all.Where(p => !allowed.Contains(p)).ToImmutableHashSet();
        var layout = new LevelLayout
        {
            StartSnake = snake,
            FoodBlocked = foodBlocked,
        };

        var result = LevelValidator.Validate(definition, layout);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.NotEnoughFoodFields, result.Error.Code);
    }

    [Fact]
    public void NapačnaZacetnaKaca_VrneInvalidStartSnake()
    {
        var definition = LevelCatalog.Get(1);
        var layout = LevelBuilder.Build(definition) with { StartSnake = [] };

        var result = LevelValidator.Validate(definition, layout);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.InvalidStartSnake, result.Error.Code);
    }

    [Fact]
    public void ManjkajociParPortala_VrneFeatureCountMismatch()
    {
        var definition = LevelCatalog.Get(4);
        var layout = LevelBuilder.Build(definition) with { Portals = [] };

        var result = LevelValidator.Validate(definition, layout);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.FeatureCountMismatch, result.Error.Code);
    }

    [Fact]
    public void PortalNaSkali_VrneSpecialOverlap()
    {
        var definition = LevelCatalog.Get(4);
        var layout = LevelBuilder.Build(definition);
        var rock = layout.Rocks.First();
        var portalCell = layout.Portals[0].A;
        var moved = layout with { Rocks = layout.Rocks.Remove(rock).Add(portalCell) };

        var result = LevelValidator.Validate(definition, moved);

        Assert.True(result.IsFailure);
        Assert.Equal(LevelValidationErrorCode.SpecialOverlap, result.Error.Code);
    }
}
