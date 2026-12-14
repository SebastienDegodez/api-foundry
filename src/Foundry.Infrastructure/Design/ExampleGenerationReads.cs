using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of <see cref="IExampleGenerationReads"/>: answers each read with the collaborator it holds and decides
/// nothing. Public for the command line's composition root, which builds the reads of its pipeline from its own adapters.
/// </summary>
public sealed class ExampleGenerationReads(
    IGenerationSettings settings,
    IContractReaderGateway contractReader,
    IApiExamplesWriterGateway writer,
    IDrawSource draws,
    AlgorithmCatalog catalog) : IExampleGenerationReads
{
    public GenerationSettings Settings(TeamSpaceId teamSpaceId) => settings.Of(teamSpaceId);

    public ValueTask<GenerationSettings> SettingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.OfAsync(teamSpaceId, cancellationToken);

    public RestContract Read(ContractDocument document) => contractReader.Read(document);

    public IDrawSource Draws() => draws;

    public AlgorithmCatalog Catalog() => catalog;

    public IApiExamplesWriterGateway Writer() => writer;

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => contractReader.ReadAsync(document, cancellationToken);
}
