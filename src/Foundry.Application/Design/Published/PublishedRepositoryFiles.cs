namespace Foundry.Application.Design.Published;

/// <summary>Published language: the paths of the files of a branch of a repository, and whether the forge cut the list short.</summary>
public sealed record PublishedRepositoryFiles(IReadOnlyList<string> Paths, bool Truncated);
