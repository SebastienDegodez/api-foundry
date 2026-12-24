namespace Foundry.Domain.ClientGeneration;

/// <summary>What the compiler told of a migration (FR-505): the lines it touches, and the fixes it accepts of them.</summary>
public sealed record MigrationAnalysis(MigrationCompilation Compiled, CallFixes Fixes);
