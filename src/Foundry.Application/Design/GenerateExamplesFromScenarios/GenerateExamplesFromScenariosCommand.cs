using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: design the examples the team's Gherkin scenarios produce for a contract and submit them for review (E1.3,
/// E1.5, PRD §9 rank 2). The feature documents are only read.
/// </summary>
public sealed record GenerateExamplesFromScenariosCommand(
    string ProposalId, TeamSpaceId TeamSpaceId, ContractDocument Contract, ValueList<FeatureDocument> Features);
