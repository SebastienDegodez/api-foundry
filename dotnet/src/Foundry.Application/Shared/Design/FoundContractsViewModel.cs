namespace Foundry.Application.Shared.Design;

/// <summary>The contract files found, their count and their paths, and whether the repository listed more files than were read (E5.6).</summary>
public sealed record FoundContractsViewModel(int Count, IReadOnlyList<string> Paths, bool Truncated);
