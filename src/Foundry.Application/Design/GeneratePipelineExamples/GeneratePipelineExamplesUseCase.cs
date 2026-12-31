using Foundry.Application.Shared;
using Foundry.Application.Proposal.Published;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesQuery"/> the way a pipeline asks for it (E1.6, E1.10), answering the draft of the
/// proposal: the pipeline offers no AI engine, so the generation runs without AI (it has no team space to choose one for),
/// and it checks no ownership, as it runs on the local team folder of the person who runs it. It reads the contract and the
/// generation settings, designs the examples and writes them as the draft; the entry point submits the draft, then
/// the Cli <c>GenerationPipeline</c> reports on the proposal, with the contract this use case read. The thin plumbing is duplicated from the
/// <c>Propose*</c> use cases, the decisions stay in <see cref="ExampleGenerations"/>.
/// <para>
/// It also writes the API's APIMetadata file beside the examples (#626), with the dispatchers <see cref="DispatchPlan"/>
/// deduces from the examples of a REST contract that no APIMetadata file of the API's folder fixes yet, and answers what it did with them; the
/// entry point merges that file into the API's own (<c>PlanMetadataMerge</c>), which it never overwrites.
/// </para>
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class GeneratePipelineExamplesUseCase(IExampleGenerationReads reads, IApiMetadataWriterGateway metadataWriter, IApiMetadataFolderGateway metadataFolder, IUserAuthorization user)
{
    public async ValueTask<PipelineExamples> GenerateAsync(GenerateExamplesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var contract = await reads.ExampleContractAsync(query.Contract, cancellationToken);
        var settings = await reads.SettingsAsync(query.TeamSpaceId, cancellationToken);
        var draws = reads.Draws();
        var dictionaries = TeamDictionaryDrafts.Dictionaries(settings, draws);
        var designed = ExampleGenerations.DesignerOf(query, contract, reads.Catalog(), settings)
            .Design(contract, ExampleGenerations.ResolutionOf(settings, dictionaries, draws));
        var slug = ApiSlug.Of(contract.Api);
        var plan = contract.Dispatchers(designed.Examples.WithoutAi(), await metadataFolder.ReadAsync(contract.Api, cancellationToken));
        var design = plan.Delivered(designed);
        var files = await ExampleGenerations.FilesAsync(
            (examples, token) => reads.Writer().WriteAsync(contract.Api, examples, token), slug, design.Examples, cancellationToken);
        if (plan.Written() is { Count: > 0 } written)
        {
            var dispatchers = written.Select(dispatch => new OperationDispatcher(dispatch.Operation(), dispatch.Dispatcher())).ToList();
            files = [.. files, new SubmittedFile(new MetadataFileName(slug).Path(), await metadataWriter.WriteAsync(contract.Api, dispatchers, cancellationToken))];
        }

        return new PipelineExamples(
            ExampleGenerations.Submission(query, contract, slug, design, dictionaries, settings.Disabled, files), contract)
        {
            Dispatchers = DispatchersViewModel.Of(plan, design.Unreachable()),
        };
    }
}
