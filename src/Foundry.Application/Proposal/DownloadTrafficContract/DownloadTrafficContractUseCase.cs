using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadTrafficContractQuery"/> (E2.4, E1.10, FR-107): the file is the document of the contract the
/// preview the person read proposed, kept by its digest, whatever the traffic received or forgotten since, and as long as
/// the team space keeps it. A preview that proposed nothing, of another flow or another team space, is refused with
/// <see cref="TrafficContractOutdatedException"/>, or <see cref="TrafficContractEmptyException"/> when the flow still has
/// no operation. The document passes the checks of E1.10 again, its whole text read for secrets (<c>DeliveryBlocked</c>).
/// Nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class DownloadTrafficContractUseCase(
    IProposedContractRepository proposedContracts,
    IAsyncDeliveryChecks checks,
    ITrafficContractConsolidation consolidation,
    IUserAuthorization user)
{
    public async ValueTask<TrafficContractFile> DownloadAsync(DownloadTrafficContractQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposed = await proposedContracts.FindAsync(new ProposedContractId(query.Previewed), query.TeamSpaceId, cancellationToken) is { } kept
            ? ProposedContractReading.Whole(kept)
            : null;
        if (proposed is null || proposed.Flow != query.Flow)
        {
            throw await NotProposedAsync(query, cancellationToken);
        }

        var delivery = new TrafficContractDelivery(proposed.Flow, proposed.Document);
        var candidate = delivery.Candidate();
        candidate.CheckedWholeWith(new AwaitedChecks(await checks.CheckAsync(candidate, cancellationToken)));
        return new TrafficContractFile(delivery.File(), proposed.Document);
    }

    /// <summary>Why nothing was proposed for that preview: the flow has no operation yet, or its contract changed since.</summary>
    private async ValueTask<Exception> NotProposedAsync(DownloadTrafficContractQuery query, CancellationToken cancellationToken) =>
        (await consolidation.ConsolidateAsync(query.TeamSpaceId, query.Flow, cancellationToken)).Empty
            ? new TrafficContractEmptyException(query.Flow)
            : new TrafficContractOutdatedException(query.Flow);
}
