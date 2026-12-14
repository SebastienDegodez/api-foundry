using Foundry.Application.Catalogue;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The contracts proposed from traffic in every team space, as the pass of the catalogue reads them (EP-001-S15): translates
/// the published query of Proposal and decision, <see cref="IProposedApis"/>, into the catalogue's own records.
/// </summary>
public sealed class ProposedApisOfTeamSpaces(IProposedApis proposed) : IProposedApisGateway
{
    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<IReadOnlyList<ProposedApiRecord>> ProposedAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ProposedApiRecord>>(
        [
            .. proposed.Proposed().Select(api => new ProposedApiRecord(
                api.Api, api.TeamSpace, api.Version, api.ProposedAt, StateOf(api.State), api.DecidedAt,
                [.. api.Operations.Select(operation => new ProposedOperationRecord(
                    operation.Method, operation.Path,
                    [.. operation.Fields.Select(field => new ProposedFieldRecord(field.Place, field.Path, field.Required, field.Types))]))])),
        ]);

    private static ProposalReviewState StateOf(ProposedApiState state) => state switch
    {
        ProposedApiState.Accepted => ProposalReviewState.Accepted,
        ProposedApiState.Rejected => ProposalReviewState.Rejected,
        _ => ProposalReviewState.InReview,
    };
}
