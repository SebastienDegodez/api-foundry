namespace Foundry.Domain.ClientGeneration;

/// <summary>A line that no longer compiles and that no breaking change explains, with what the compiler says of it (FR-505).</summary>
public sealed record UnexplainedLine(SourceLine Line, string Message);
