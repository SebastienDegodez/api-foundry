using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The fixes of a migration could not be written (FR-505): <paramref name="files"/> changed since they were read, are read-only or
/// cannot be written. Nothing is then written, but in <paramref name="left"/>: files already fixed that could not be put back.
/// </summary>
public sealed class FixesNotWrittenException(IReadOnlyList<RepositoryPath> files, IReadOnlyList<RepositoryPath> left) : Exception(Reason)
{
    public const string Reason = "FixesNotWritten";

    public IReadOnlyList<RepositoryPath> Files { get; } = files;

    public IReadOnlyList<RepositoryPath> Left { get; } = left;
}
