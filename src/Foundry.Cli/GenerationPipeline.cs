using Foundry.Application.TeamSpace;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Cli;

/// <summary>
/// The composition root of one pipeline run: the adapters of the infrastructure wired with constructors to the use cases the
/// page calls, then to <see cref="RunPipelineGenerationUseCase"/>, which chains them (E1.6). The proposal lives in memory
/// for the run.
/// </summary>
internal sealed class GenerationPipeline
{
    private readonly TeamSpaceFolder folder;
    private readonly RunPipelineGenerationUseCase run;

    public GenerationPipeline(TeamSpaceFolder folder, ReviewPage reviewPage)
    {
        this.folder = folder;
        var contractReader = new OpenApiContractReader();
        var teamFolder = new FileSystemTeamFolder(folder.Directory);
        var proposals = new InMemoryProposalStore();
        var deliveries = new DeliverySources(new YamlRejectionFilter(), new ParsedDeliveryChecks(),
            new TeamFolderPullRequestLanguages(teamFolder), new MessagesPullRequestWording(), reviewPage);
        var generation = new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, teamFolder)), contractReader,
            new YamlApiExamplesWriter(), new DigestDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        run = new RunPipelineGenerationUseCase(
            generation,
            proposals,
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            deliveries,
            new ZipArchiveWriter(),
            new YamlContractOutlines());
    }

    public Task<PipelineGenerationViewModel> RunAsync(ContractDocument contract, IReadOnlyList<Technique> techniques, CancellationToken cancellationToken) =>
        run.RunAsync(new RunPipelineGenerationCommand(Guid.NewGuid().ToString(), folder.TeamSpace, contract, techniques), cancellationToken);
}
