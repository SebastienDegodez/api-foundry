using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Command: one pass that keeps what Microcks holds now, run by the projector, one replica at a time (FR-102).</summary>
public sealed record KeepMicrocksReadingCommand(PassId PassId);
