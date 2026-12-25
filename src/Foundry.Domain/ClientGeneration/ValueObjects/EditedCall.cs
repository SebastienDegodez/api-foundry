namespace Foundry.Domain.ClientGeneration;

/// <summary>A line of the consumer's code, and one breaking change that touches it (FR-505).</summary>
public sealed record EditedCall(SourceLine Line, ClassifiedChange Change);
