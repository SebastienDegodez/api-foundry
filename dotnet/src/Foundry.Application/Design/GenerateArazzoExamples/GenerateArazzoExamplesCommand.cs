using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: give each step of an existing Arazzo document an example of the contract coherent with the earlier steps, and
/// submit the new ones for review (E3.8, E3.4, E1.5). The Arazzo document is only read.
/// </summary>
public sealed record GenerateArazzoExamplesCommand(string ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, ArazzoDocument Arazzo);
