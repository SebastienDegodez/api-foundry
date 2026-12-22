using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// One compilation of the consumer's code (FR-505): what the compiler refuses, and the projects it could not read to the end,
/// whose other lines it says nothing of.
/// </summary>
public sealed record CompilerRun(ValueList<CompilerFinding> Findings, ValueList<RepositoryPath> Unread)
{
    /// <summary>The findings that were not there before.</summary>
    internal IEnumerable<CompilerFinding> Since(CompilerRun before) => Findings.Except(before.Findings);
}
