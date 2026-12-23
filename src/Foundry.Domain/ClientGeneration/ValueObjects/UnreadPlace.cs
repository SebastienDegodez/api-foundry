namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a migration could not read of the consumer's repository (FR-505), where calls may be missing from the list: a project,
/// for one of its frameworks (<c>netstandard2.0</c>) when the others were read, empty otherwise; a file or a folder.
/// </summary>
public sealed record UnreadPlace(RepositoryPath Path, string Framework)
{
    /// <summary>This path as a whole.</summary>
    public static UnreadPlace Whole(RepositoryPath path) => new(path, string.Empty);
}
