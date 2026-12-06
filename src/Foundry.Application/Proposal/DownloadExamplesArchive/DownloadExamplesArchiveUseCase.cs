using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadExamplesArchiveQuery"/>: packs the files of the approved snapshot into one archive each
/// time; refused before approval.
/// </summary>
public sealed class DownloadExamplesArchiveUseCase(IProposalRepository proposals, IArchiveWriterGateway archiveWriter)
{
    public ExamplesArchiveViewModel Handle(DownloadExamplesArchiveQuery query)
    {
        var snapshot = (proposals.Find(query.ProposalId, query.TeamSpaceId) ?? throw new ProposalNotFoundException(query.ProposalId)).ApprovedSnapshot();
        var files = snapshot.Files();
        return new ExamplesArchiveViewModel(snapshot.ArchiveName(), new ValueList<string>(files.Paths()), archiveWriter.Pack(files));
    }
}
