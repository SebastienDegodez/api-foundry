using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: design the examples the team's Gherkin scenarios produce for a contract and answer the draft of their proposal
/// (E1.3, E1.5, PRD §9 rank 2). The feature documents are only read.
/// </summary>
public sealed record GenerateExamplesFromScenariosQuery(
    string ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features);
