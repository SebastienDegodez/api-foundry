using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesQuery"/> the way a pipeline asks for it (E1.6, E1.10), answering the draft of the
/// proposal: the pipeline offers no AI engine, so the generation runs without AI (it has no team space to choose one for),
/// and it checks no ownership, as it runs on the local team folder of the person who runs it. It reads the contract and the
/// generation settings, designs the examples and writes them as the draft; the entry point submits the draft, then
/// the Cli <c>GenerationPipeline</c> reports on the proposal, with the contract this use case read. The thin plumbing is duplicated from the
/// <c>Propose*</c> use cases, the decisions stay in <see cref="ExampleGenerations"/>.
/// </summary>
public sealed class GeneratePipelineExamplesUseCase(IExampleGenerationReads reads, IApiMetadataWriterGateway metadataWriter, IApiMetadataFolderGateway metadataFolder)
{
    public async ValueTask<PipelineExamples> GenerateAsync(GenerateExamplesQuery query, CancellationToken cancellationToken)
    {
        _ = (metadataWriter, metadataFolder);
        var contract = await reads.ReadAsync(query.Contract, cancellationToken);
        var settings = await reads.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var draws = reads.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var design = ExampleGenerations.DesignerOf(query, reads.Catalog(), settings)
            .Design(contract, ExampleGenerations.ResolutionOf(settings, dictionaries, draws));
        var slug = ApiSlug.Of(contract.Api);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => reads.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        return new PipelineExamples(
            ExampleGenerations.Submission(query, contract, slug, design, dictionaries, files), contract);
    }
}
