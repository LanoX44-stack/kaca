using System.Collections.Immutable;
using Kaca.Core.Common;

namespace Kaca.Core.Skins;

/// <summary>Barvna paleta skina; vse barve so v obliki #RRGGBB. Aurora je neobvezna mavrična paleta.&lt;/summary>
public sealed record SkinPalette(
    string Head,
    string Body,
    string BodyAlt,
    string Accent,
    ImmutableArray<string> Aurora = default)
{
    public const string HexFormatMessage = "mora biti v obliki #RRGGBB";

    public ImmutableArray<string> AuroraColors => Aurora.IsDefault ? [] : Aurora;

    public bool HasAurora => !Aurora.IsDefaultOrEmpty;

    public static bool IsValidHex(string? value)
    {
        if (value is null || value.Length != 7 || value[0] != '#')
        {
            return false;
        }

        for (var i = 1; i < value.Length; i++)
        {
            if (!Uri.IsHexDigit(value[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static Result ValidateHex(string? value, string fieldName = "Barva")
    {
        return IsValidHex(value)
            ? Result.Ok()
            : Result.Fail($"{fieldName} mora biti v obliki #RRGGBB (bilo je '{value ?? "null"}').");
    }

    public Result Validate()
    {
        var head = ValidateHex(Head, "Head");
        if (head.IsFailure)
        {
            return head;
        }

        var body = ValidateHex(Body, "Body");
        if (body.IsFailure)
        {
            return body;
        }

        var bodyAlt = ValidateHex(BodyAlt, "BodyAlt");
        if (bodyAlt.IsFailure)
        {
            return bodyAlt;
        }

        var accent = ValidateHex(Accent, "Accent");
        if (accent.IsFailure)
        {
            return accent;
        }

        if (!Aurora.IsDefault)
        {
            if (Aurora.Length == 0)
            {
                return Result.Fail("Aurora paleta mora biti neobvezna, če pa je podana, mora vsebovati vsaj eno barvo.");
            }

            for (var i = 0; i < Aurora.Length; i++)
            {
                var aurora = ValidateHex(Aurora[i], $"Aurora[{i}]");
                if (aurora.IsFailure)
                {
                    return aurora;
                }
            }
        }

        return Result.Ok();
    }

    public bool Equals(SkinPalette? other)
    {
        return other is not null
            && string.Equals(Head, other.Head, StringComparison.Ordinal)
            && string.Equals(Body, other.Body, StringComparison.Ordinal)
            && string.Equals(BodyAlt, other.BodyAlt, StringComparison.Ordinal)
            && string.Equals(Accent, other.Accent, StringComparison.Ordinal)
            && Aurora.SequenceEqual(other.Aurora);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Head, StringComparer.Ordinal);
        hash.Add(Body, StringComparer.Ordinal);
        hash.Add(BodyAlt, StringComparer.Ordinal);
        hash.Add(Accent, StringComparer.Ordinal);
        foreach (var color in AuroraColors)
        {
            hash.Add(color, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}
