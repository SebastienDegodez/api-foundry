namespace Foundry.Application.TeamSpace;

/// <summary>The paths of the files of a branch, and whether the forge cut the list short.</summary>
public sealed record BranchFiles(IReadOnlyList<string> Paths, bool Truncated);
