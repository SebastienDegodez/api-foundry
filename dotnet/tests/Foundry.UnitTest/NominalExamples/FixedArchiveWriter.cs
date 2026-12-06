using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>Double of the archive writer: answers the files' paths as bytes. The real ZIP writer is proven in the entry point. Port of FixedArchiveWriter.java.</summary>
internal sealed class FixedArchiveWriter : IArchiveWriterGateway
{
    public byte[] Pack(ProposedFiles files) => Encoding.UTF8.GetBytes(string.Join("\n", files.Paths()));
}
