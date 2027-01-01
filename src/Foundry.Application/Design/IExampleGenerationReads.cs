using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what an example generation reads, without side effect: the team space's generation settings
/// (E1.7, E1.16), the contract (<see cref="IContractReaderGateway.ReadAsync"/>, inherited so that no use case takes the reader
/// beside these reads), the seeded draws, the algorithm catalogue and the writers of the APIExamples and
/// APIMetadata texts (a pure serialisation, no I/O). Served by an internal forwarding adapter of Infrastructure that decides nothing.
/// </summary>
public interface IExampleGenerationReads : IContractReaderGateway
{
    /// <summary>The same settings, read without blocking.</summary>
    ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    IDrawSource Draws();

    AlgorithmCatalog Catalog();

    IApiExamplesWriterGateway Writer();

    /// <summary>The writer of the APIMetadata text, as pure.</summary>
    IApiMetadataWriterGateway MetadataWriter();
}
