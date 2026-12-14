using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: give each step of an existing Arazzo document an example of the contract coherent with the earlier steps, and
/// answer the draft of the proposal of the new ones (E3.8, E3.4, E1.5), none when no example is new. The Arazzo document is
/// only read. The caller reads what each step was given with <see cref="ReadArazzoExamplesQuery"/>.
/// </summary>
public sealed record GenerateArazzoExamplesQuery(ProposalId ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, ArazzoDocument Arazzo);
