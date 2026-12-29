using System.Collections.Immutable;
using Kaca.Core.Common;
using Kaca.Core.Game;

namespace Kaca.Core.Levels;

public enum LevelValidationErrorCode
{
    InvalidDimensions,
    InvalidStartSnake,
    RockCountMismatch,
    RockOutOfBounds,
    StartAreaBlocked,
    FeatureCountMismatch,
    SpecialOutOfBounds,
    SpecialOverlap,
    FeatureInStartArea,
    InvalidPortalPair,
    InvalidGuardLoop,
    GuardLoopOnWall,
    InvalidDragonStart,
    UnreachableCells,
    NotEnoughFoodFields,
}

public sealed record LevelValidationError(LevelValidationErrorCode Code, string Message);

/// <summary>Preveri vse strukturne invariante zgrajene stopnje.</summary>
public static class LevelValidator
{
    public const int MinimumFoodFields = 20;
    public const int GuardLoopLength = 10;

    public static Result<LevelLayout, LevelValidationError> Validate(
        LevelDefinition definition,
        LevelLayout layout)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(layout);

        if (definition.Width < 5 || definition.Height < 5)
        {
            return Fail(LevelValidationErrorCode.InvalidDimensions, "Mreža mora biti velika najmanj 5 × 5.");
        }

        var center = new Position(definition.Width / 2, definition.Height / 2);
        ImmutableArray<Position> expectedSnake =
        [
            center,
            center.Translate(Direction.Left),
            center.Translate(Direction.Left).Translate(Direction.Left),
        ];

        if (layout.StartSnake.IsDefaultOrEmpty || !layout.StartSnake.SequenceEqual(expectedSnake))
        {
            return Fail(
                LevelValidationErrorCode.InvalidStartSnake,
                "Začetna kača mora imeti glavo na (W/2, H/2) in telo dolžine 3 v levo.");
        }

        var startRegion = LevelBuilder.StartRegion(definition);
        var startSnake = expectedSnake.ToHashSet();
        var rocks = layout.Rocks ?? ImmutableHashSet<Position>.Empty;

        if (rocks.Count != definition.Mechanics.RockCount)
        {
            return Fail(
                LevelValidationErrorCode.RockCountMismatch,
                $"Pričakovanih {definition.Mechanics.RockCount} skal, najdenih {rocks.Count}.");
        }

        foreach (var rock in rocks)
        {
            if (!rock.IsWithin(definition.Width, definition.Height))
            {
                return Fail(LevelValidationErrorCode.RockOutOfBounds, $"Skala {rock} je zunaj mreže.");
            }

            if (startRegion.Contains(rock))
            {
                return Fail(LevelValidationErrorCode.StartAreaBlocked, $"Skala {rock} je v začetnem območju 5 × 5.");
            }
        }

        var usedSpecials = new HashSet<Position>();
        var permanentFoodBlockers = new HashSet<Position>();
        var iceTiles = layout.IceTiles ?? ImmutableHashSet<Position>.Empty;

        ImmutableArray<PortalPair> portals = layout.Portals.IsDefault ? [] : layout.Portals;
        if (portals.Length != definition.Mechanics.PortalPairs)
        {
            return Fail(
                LevelValidationErrorCode.FeatureCountMismatch,
                $"Pričakovanih {definition.Mechanics.PortalPairs} parov portalov, najdenih {portals.Length}.");
        }

        var portalLabels = new HashSet<char>();
        foreach (var pair in portals)
        {
            if (pair is null || pair.Label == '\0' || !portalLabels.Add(pair.Label) || pair.A == pair.B)
            {
                return Fail(LevelValidationErrorCode.InvalidPortalPair, "Par portalov mora imeti unikatno oznako in dve različni polji.");
            }

            foreach (var cell in new[] { pair.A, pair.B })
            {
                var error = CheckSpecialCell(cell, definition, rocks, startRegion, usedSpecials);
                if (error is not null)
                {
                    return Fail(error.Code, error.Message);
                }

                usedSpecials.Add(cell);
                permanentFoodBlockers.Add(cell);
            }
        }

        if (iceTiles.Count != definition.Mechanics.IceTileCount)
        {
            return Fail(
                LevelValidationErrorCode.FeatureCountMismatch,
                $"Pričakovanih {definition.Mechanics.IceTileCount} ledenih polj, najdenih {iceTiles.Count}.");
        }

        foreach (var ice in iceTiles)
        {
            var error = CheckSpecialCell(ice, definition, rocks, startRegion, usedSpecials);
            if (error is not null)
            {
                return Fail(error.Code, error.Message);
            }

            usedSpecials.Add(ice);
        }

        var vents = layout.Vents ?? ImmutableHashSet<Position>.Empty;
        if (vents.Count != definition.Mechanics.FireVentCount)
        {
            return Fail(
                LevelValidationErrorCode.FeatureCountMismatch,
                $"Pričakovanih {definition.Mechanics.FireVentCount} ognjenih odprtin, najdenih {vents.Count}.");
        }

        foreach (var vent in vents)
        {
            var error = CheckSpecialCell(vent, definition, rocks, startRegion, usedSpecials);
            if (error is not null)
            {
                return Fail(error.Code, error.Message);
            }

            usedSpecials.Add(vent);
            permanentFoodBlockers.Add(vent);
        }

        ImmutableArray<GuardLoop> guardLoops = layout.GuardLoops.IsDefault ? [] : layout.GuardLoops;
        if (guardLoops.Length != definition.Mechanics.GuardLoopCount)
        {
            return Fail(
                LevelValidationErrorCode.FeatureCountMismatch,
                $"Pričakovanih {definition.Mechanics.GuardLoopCount} zank stražarjev, najdenih {guardLoops.Length}.");
        }

        var guardIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var loop in guardLoops)
        {
            if (loop is null
                || string.IsNullOrWhiteSpace(loop.Id)
                || !guardIds.Add(loop.Id)
                || loop.Cells.IsDefaultOrEmpty
                || loop.Cells.Length != GuardLoopLength)
            {
                return Fail(
                    LevelValidationErrorCode.InvalidGuardLoop,
                    $"Vsaka zanka stražarja mora imeti unikaten ID in natanko {GuardLoopLength} polj.");
            }

            foreach (var cell in loop.Cells)
            {
                if (rocks.Contains(cell))
                {
                    return Fail(LevelValidationErrorCode.GuardLoopOnWall, $"Zanka stražarja {loop.Id} poteka čez skalo {cell}.");
                }

                var error = CheckSpecialCell(cell, definition, rocks, startRegion, usedSpecials);
                if (error is not null)
                {
                    return Fail(error.Code, error.Message);
                }
            }

            foreach (var cell in loop.Cells)
            {
                usedSpecials.Add(cell);
                permanentFoodBlockers.Add(cell);
            }
        }

        ImmutableArray<Position> dragonStart = layout.DragonStart.IsDefault ? [] : layout.DragonStart;
        if (definition.Mechanics.Dragon)
        {
            if (dragonStart.Length != 4)
            {
                return Fail(LevelValidationErrorCode.InvalidDragonStart, "Zmaj mora imeti natanko 4 segmente.");
            }

            foreach (var segment in dragonStart)
            {
                var error = CheckSpecialCell(segment, definition, rocks, startRegion, usedSpecials);
                if (error is not null)
                {
                    return Fail(error.Code, error.Message);
                }

                usedSpecials.Add(segment);
                permanentFoodBlockers.Add(segment);
            }
        }
        else if (dragonStart.Length != 0)
        {
            return Fail(LevelValidationErrorCode.FeatureCountMismatch, "Stopnja brez Zmaja ne sme imeti začetnih segmentov Zmaja.");
        }

        // Vsa ne-blokirana polja morajo biti dosegljiva od začetne glave.
        var visited = new HashSet<Position> { center };
        var queue = new Queue<Position>();
        queue.Enqueue(center);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in current.Neighbors())
            {
                if (next.IsWithin(definition.Width, definition.Height)
                    && !rocks.Contains(next)
                    && visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        for (var y = 0; y < definition.Height; y++)
        {
            for (var x = 0; x < definition.Width; x++)
            {
                var position = new Position(x, y);
                if (!rocks.Contains(position) && !visited.Contains(position))
                {
                    return Fail(LevelValidationErrorCode.UnreachableCells, $"Polje {position} ni dosegljivo od začetne glave.");
                }
            }
        }

        var foodBlocked = layout.FoodBlocked ?? ImmutableHashSet<Position>.Empty;
        var validFoodCount = 0;
        for (var y = 0; y < definition.Height; y++)
        {
            for (var x = 0; x < definition.Width; x++)
            {
                var position = new Position(x, y);
                if (!rocks.Contains(position)
                    && !foodBlocked.Contains(position)
                    && !permanentFoodBlockers.Contains(position)
                    && !startSnake.Contains(position))
                {
                    validFoodCount++;
                }
            }
        }

        if (validFoodCount < MinimumFoodFields)
        {
            return Fail(
                LevelValidationErrorCode.NotEnoughFoodFields,
                $"Na voljo je le {validFoodCount} veljavnih polj za jabolko; potrebnih je najmanj {MinimumFoodFields}.");
        }

        return Result<LevelLayout, LevelValidationError>.Ok(layout);
    }

    private static LevelValidationError? CheckSpecialCell(
        Position cell,
        LevelDefinition definition,
        ImmutableHashSet<Position> rocks,
        ImmutableHashSet<Position> startRegion,
        HashSet<Position> usedSpecials)
    {
        if (!cell.IsWithin(definition.Width, definition.Height))
        {
            return new LevelValidationError(LevelValidationErrorCode.SpecialOutOfBounds, $"Posebno polje {cell} je zunaj mreže.");
        }

        if (startRegion.Contains(cell))
        {
            return new LevelValidationError(LevelValidationErrorCode.FeatureInStartArea, $"Posebno polje {cell} je v začetnem območju 5 × 5.");
        }

        if (rocks.Contains(cell) || usedSpecials.Contains(cell))
        {
            return new LevelValidationError(LevelValidationErrorCode.SpecialOverlap, $"Posebno polje {cell} se prekriva z drugo vsebino.");
        }

        return null;
    }

    private static Result<LevelLayout, LevelValidationError> Fail(LevelValidationErrorCode code, string message)
    {
        return Result<LevelLayout, LevelValidationError>.Fail(new LevelValidationError(code, message));
    }
}
