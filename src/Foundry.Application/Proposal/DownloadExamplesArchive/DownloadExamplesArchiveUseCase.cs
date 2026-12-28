using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadExamplesArchiveQuery"/>: packs the files of the approved snapshot into one archive each
/// time; refused before approval.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class DownloadExamplesArchiveUseCase(IProposalRepository proposals, IArchiveWriterGateway archiveWriter, IUserAuthorization user)
{
    public async ValueTask<ExamplesArchiveViewModel> HandleAsync(DownloadExamplesArchiveQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var snapshot = (await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(query.ProposalId)).ApprovedSnapshot();
        var files = snapshot.Files();
        return new ExamplesArchiveViewModel(snapshot.ArchiveName(), new ValueList<string>(files.Paths()), await archiveWriter.PackAsync(files, cancellationToken));
    }
}
