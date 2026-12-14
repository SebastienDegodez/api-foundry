using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Command: report on the proposal of the examples a pipeline generated for a contract and a team space, then check and
/// export them (E1.6, E1.10). The proposal lives only for the run: the entry point generated and submitted it under this
/// identifier first, and read the contract
/// (<paramref name="Read"/>).
/// </summary>
public sealed record RunPipelineGenerationCommand(string ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, RestContract Read);
