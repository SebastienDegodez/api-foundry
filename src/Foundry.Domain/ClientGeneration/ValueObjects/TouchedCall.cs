using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>A call a migration touches: a line of the consumer's code that no longer compiles, and the breaking changes that touch it (FR-505).</summary>
public sealed record TouchedCall(SourceLine Line, ValueList<ClassifiedChange> Changes);
