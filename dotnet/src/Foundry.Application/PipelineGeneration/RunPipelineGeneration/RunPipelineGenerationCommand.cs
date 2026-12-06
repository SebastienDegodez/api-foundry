using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Command: generate the examples of a contract for a team space the way a pipeline asks for them, then check and export
/// them (E1.6, E1.10). The proposal it creates lives only for the run; an empty selection of techniques means the standard
/// ones.
/// </summary>
public sealed record RunPipelineGenerationCommand(string ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, IReadOnlyList<Technique> Techniques);
