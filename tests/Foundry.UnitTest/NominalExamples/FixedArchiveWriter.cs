using System.Text;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>Double of the archive writer: answers the files' paths as bytes. The real ZIP writer is proven in the entry point.</summary>
internal sealed class FixedArchiveWriter : IArchiveWriterGateway
{
    public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromResult(Encoding.UTF8.GetBytes(string.Join("\n", files.Paths())));
}
