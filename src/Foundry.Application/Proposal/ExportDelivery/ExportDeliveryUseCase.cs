using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ExportDeliveryQuery"/> through the <see cref="IDeliverySources"/>: the files of the proposal's
/// candidate, without the examples of rejected items, and their archive, once the checks of E1.10 found no failure in
/// them; refused with <see cref="DeliveryBlockedException"/> while a check fails (P-I5), or
/// <see cref="ProposalNotFoundException"/>. Nothing is stored or frozen, no event is raised.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ExportDeliveryUseCase(IProposalRepository proposals, IDeliverySources deliveries, IArchiveWriterGateway archiveWriter, IUserAuthorization user)
{
    public async ValueTask<DeliveryExportViewModel> HandleAsync(ExportDeliveryQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var proposal = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(query.ProposalId);
        var candidate = DeliveryGate.Candidate(proposal, deliveries.Filter, await deliveries.WriterAsync(query.TeamSpaceId, cancellationToken));
        var content = DeliveryGate.Export(candidate, await deliveries.CheckAsync(candidate, cancellationToken));
        var files = content.Files();
        return new DeliveryExportViewModel(content.ArchiveName(), new ValueList<ProposedFile>(files), await archiveWriter.PackAsync(files, cancellationToken));
    }
}
