using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: design the examples of an API Microcks imported with the selected techniques and answer the draft of their proposal, in
/// the caller's team space (E1.1, E1.5), when the API is the team's own or common (API ownership rule).
/// </summary>
public sealed record ProposeImportedApiExamplesQuery(
    string ProposalId,
    TeamSpaceId TeamSpaceId,
    ApiIdentity Api,
    ValueList<Technique> Techniques);
