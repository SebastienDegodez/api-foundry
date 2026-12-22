using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Read model of a migration analysed (FR-505): the touched calls, each a line with the breaking changes that touch it; the
/// breaking changes of the operations used that touch none, to check by hand; the lines that no longer compile without a
/// breaking change to explain them; how many lines already failed before; and the projects the compiler did not read to the
/// end, whose lines may be missing.
/// </summary>
public sealed record TouchedCallsViewModel(ClientMigration Migration, IReadOnlyList<TouchedCall> Calls, IReadOnlyList<ClassifiedChange> ToCheck)
{
    public IReadOnlyList<UnexplainedLine> Unexplained { get; init; } = [];

    public IReadOnlyList<RepositoryPath> UnreadProjects { get; init; } = [];

    public int AlreadyFailing { get; init; }
}
