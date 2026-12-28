using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The content of a file of a repository: its identity in git, which changes with it, and its size in bytes; none when the forge does not tell it before it is read.</summary>
public sealed record RepositoryContent(BlobId Id, long? Size)
{
    /// <summary>Whether the forge already tells that it is longer than what is kept of a team.</summary>
    internal bool IsTooLong() => Size > RepositoryText.Longest;
}
