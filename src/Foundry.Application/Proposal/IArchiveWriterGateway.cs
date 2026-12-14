using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Packs files into one archive, entries in the given order, and returns its content.</summary>
public interface IArchiveWriterGateway
{

    /// <summary>Packs the files, entries in the given order, and returns the content of the archive.</summary>
    ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken);
}
