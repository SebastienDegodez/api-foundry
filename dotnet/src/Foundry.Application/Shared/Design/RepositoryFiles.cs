namespace Foundry.Application.Shared.Design;

/// <summary>The paths of the files of a branch, and whether the forge cut the list short.</summary>
public sealed record RepositoryFiles(IReadOnlyList<string> Paths, bool Truncated);
