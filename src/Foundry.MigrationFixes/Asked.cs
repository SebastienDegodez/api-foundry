using System.Text;
using Microsoft.CodeAnalysis;

namespace Foundry.MigrationFixes;

/// <summary>
/// One change to look for, as <c>foundry migrate</c> asks it: its rank, the member of the client it changes and what its guide
/// makes of it. The guide is text written by others: it is parsed, never run, and none of it is written in the consumer's code.
/// </summary>
internal sealed class Asked
{
    private Asked(string rank, ClientMember changed, GuideTransformation transformation)
    {
        Rank = rank;
        Changed = changed;
        Transformation = transformation;
    }

    public string Rank { get; }

    public ClientMember Changed { get; }

    public GuideTransformation Transformation { get; }

    /// <summary>The change, when its guide makes one of the very member asked: a guide that names it otherwise is of another code.</summary>
    public static Asked? Read(string[] fields) =>
        GuideTransformation.Between(Text(fields[3]), Text(fields[4])) is { } transformation && transformation.Member == fields[2]
            ? new Asked(fields[0], new ClientMember(fields[1], fields[2]), transformation)
            : null;

    private static string Text(string encoded) => Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
}
