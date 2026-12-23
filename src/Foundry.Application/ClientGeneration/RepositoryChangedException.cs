using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: files of the consumer's repository changed while it was analysed (FR-505): a command its build runs wrote there, or
/// someone did meanwhile. The list would be of other lines than theirs, and « nothing was written » would not be true.
/// </summary>
public sealed class RepositoryChangedException(IReadOnlyList<RepositoryPath> files) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryChanged";

    /// <summary>The files, from the root of the repository.</summary>
    public IReadOnlyList<RepositoryPath> Files { get; } = files;
}
