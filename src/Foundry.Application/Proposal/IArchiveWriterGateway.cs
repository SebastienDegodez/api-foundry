using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Packs files into one archive, entries in the given order, and returns its content.</summary>
public interface IArchiveWriterGateway
{
    byte[] Pack(ProposedFiles files);
}
