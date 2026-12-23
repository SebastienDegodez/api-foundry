namespace Foundry.Domain.ClientGeneration;

/// <summary>A place of the consumer's code the compiler refuses (FR-505).</summary>
public sealed record CompilerFinding(SourceLine Line, CompilerWords Words);
