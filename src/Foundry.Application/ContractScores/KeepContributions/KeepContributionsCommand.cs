using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command of a pass of the catalogue: keep what Foundry and Microcks add to each API, and tell what moved since the last pass.</summary>
public sealed record KeepContributionsCommand(PassId PassId);
