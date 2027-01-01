using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiMetadata;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of <see cref="IExampleGenerationReads"/>: answers each read with the collaborator it holds and decides
/// nothing. Built by <c>DesignModule.ExampleGenerationReadsOf</c> for the command line's composition root.
/// </summary>
internal sealed class ExampleGenerationReads(
    IGenerationSettings settings,
    IContractReaderGateway contractReader,
    IApiExamplesWriterGateway writer,
    IDrawSource draws,
    AlgorithmCatalog catalog) : IExampleGenerationReads
{
    public ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.OfAsync(teamSpaceId, cancellationToken);

    public IDrawSource Draws() => draws;

    public AlgorithmCatalog Catalog() => catalog;

    public IApiExamplesWriterGateway Writer() => writer;

    public IApiMetadataWriterGateway MetadataWriter() => new YamlApiMetadataWriter();

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => contractReader.ReadAsync(document, cancellationToken);

    public ValueTask<IExampleContract> ExampleContractAsync(ContractDocument document, CancellationToken cancellationToken) =>
        contractReader.ExampleContractAsync(document, cancellationToken);
}
