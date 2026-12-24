using System.Text;
using Microsoft.CodeAnalysis;

namespace Foundry.MigrationFixes;

/// <summary>
/// One change to look for, as <c>foundry migrate</c> asks it: its rank, the member of the client it changes (its type by its full
/// name) and what its guide makes of it. A type nested in another is named as if it were not, as <c>foundry migrate</c> reads the client. The guide is text written by others: it is parsed, never run, and none of it is written
/// in the consumer's code.
/// </summary>
internal sealed class Asked
{
    /// <summary>The name of the file the changes are asked in, a line each, its fields between tabs, the calls of the guide in Base64.</summary>
    public const string File = "foundry-migration.asked";

    private Asked(string rank, string type, string member, GuideTransformation transformation)
    {
        Rank = rank;
        Type = type;
        Member = member;
        Transformation = transformation;
    }

    public string Rank { get; }

    public string Type { get; }

    public string Member { get; }

    public GuideTransformation Transformation { get; }

    /// <summary>The changes a guide describes the transformation of, among those asked in this file.</summary>
    public static IReadOnlyList<Asked> In(AdditionalText file, CancellationToken cancellationToken) =>
        [.. (file.GetText(cancellationToken)?.ToString() ?? string.Empty).Split('\n').Select(line => line.TrimEnd('\r').Split('\t')).Where(fields => fields.Length == 5).Select(Read).OfType<Asked>()];

    /// <summary>Whether it is about this member of the client, of that type or of one that derives from it.</summary>
    public bool IsOf(ITypeSymbol? type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.ContainingNamespace?.ToDisplayString() + "." + current.Name == Type)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The change, when its guide makes one of the very member asked: a guide that names it otherwise is of another code.</summary>
    private static Asked? Read(string[] fields) =>
        GuideTransformation.Between(Text(fields[3]), Text(fields[4])) is { } transformation && transformation.Member == fields[2]
            ? new Asked(fields[0], fields[1], fields[2], transformation)
            : null;

    private static string Text(string encoded) => Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
}
