using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: one reading of Microcks for the delivered examples of every team space, run by the projection (FR-104).</summary>
public sealed record ReadMicrocksExamplesCommand(PassId PassId);
