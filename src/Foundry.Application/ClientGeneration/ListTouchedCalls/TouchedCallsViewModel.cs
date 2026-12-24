using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Read model of a migration analysed (FR-505): the touched calls, each a line with the breaking changes that touch it; the
/// breaking changes of the operations used that touch none, to check by hand; the lines that no longer compile without a
/// breaking change to explain them; how many lines already failed before; and the projects, frameworks and files the
/// compiler did not read to the end, whose lines may be missing.
/// </summary>
public sealed record TouchedCallsViewModel(ClientMigration Migration, IReadOnlyList<TouchedCall> Calls, IReadOnlyList<ClassifiedChange> ToCheck)
{
    public IReadOnlyList<UnexplainedLine> Unexplained { get; init; } = [];

    public IReadOnlyList<UnreadPlace> Unread { get; init; } = [];

    public int AlreadyFailing { get; init; }

    /// <summary>The fix of each call, or why it has none, in the order of <see cref="Calls"/>.</summary>
    public IReadOnlyList<CallFixViewModel> Fixes { get; init; } = [];

    /// <summary>The files the fixes proposed change, as they were read and as they would be written.</summary>
    public IReadOnlyList<FixedFile> Files { get; init; } = [];
}

/// <summary>The fix proposed for a touched call, the lines it changes before and after; none, and why, for a call without fix (FR-505).</summary>
public sealed record CallFixViewModel(TouchedCall Call, MissingFix Missing, ChangedLines? Lines);
