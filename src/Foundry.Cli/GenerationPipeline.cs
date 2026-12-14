using Foundry.Application.TeamSpace;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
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
        var gate = new DeliveryGate(new YamlRejectionFilter(), new ParsedDeliveryChecks());
        var deliveries = new DeliverySources(gate, new TeamFolderPullRequestLanguages(teamFolder), new MessagesPullRequestWording(), reviewPage);
        run = new RunPipelineGenerationUseCase(
            contractReader,
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, teamFolder)),
            new YamlApiExamplesWriter(),
            new RegisteredAlgorithmDeclarations(),
            new DigestDrawSource(),
            proposals,
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            deliveries,
            new ZipArchiveWriter(),
            new YamlContractOutlines());
    }

    public PipelineGenerationViewModel Run(ContractDocument contract, IReadOnlyList<Technique> techniques) =>
        run.Run(new RunPipelineGenerationCommand(Guid.NewGuid().ToString(), folder.TeamSpace, contract, techniques));
}
