using System.Globalization;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the sheet of a group of operations for an agent, in Markdown (P5.4), as <see cref="DescribeApiUseCase"/> just described the group to the entry
/// point, which says how each call is typed. The sheet reads nothing else.
/// </summary>
public sealed record WriteAgentSheetQuery(ApiIdentity Api, string? Group, IReadOnlyList<TypedOperation> Operations, Language Language);

/// <summary>An operation described, and the command that calls it.</summary>
public sealed record TypedOperation(NamedOperationViewModel Operation, string? Command)
{
    /// <summary>The command, on the one line it is read on; none when a name of the contract breaks that line, or hides a character in it.</summary>
    internal string? SafeCommand => Command is { } command && !command.EnumerateRunes().Any(Hides) ? command : null;

    private static bool Hides(Rune character) => Rune.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format
        or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}
