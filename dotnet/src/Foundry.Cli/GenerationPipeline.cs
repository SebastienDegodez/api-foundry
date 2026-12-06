using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Rejections;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Cli;

/// <summary>What one pipeline run answered: the contract's overview, the coverage per operation and the verdict of the delivery checks.</summary>
internal sealed record PipelineResult(ContractOverviewViewModel Overview, OperationCoverageReportViewModel Coverage, DeliveryVerdict Verdict);

/// <summary>
/// The use cases of the web page wired for one pipeline run, in one team space, then chained in the order the page calls
/// them: inspect the contract, generate, check, report the coverage per operation (E1.6, E1.10, E5.4). The proposal lives in
/// memory for the run. The checked files are exported by <see cref="Export"/> once no check failed.
/// </summary>
internal sealed class GenerationPipeline
{
    private readonly TeamSpaceFolder folder;
    private readonly InspectContractUseCase inspect;
    private readonly GenerateExamplesUseCase generate;
    private readonly CheckDeliveryUseCase check;
    private readonly ReportOperationCoverageUseCase coverage;
    private readonly ExportDeliveryUseCase export;
    private ProposalId proposal = new(Guid.NewGuid().ToString());

    public GenerationPipeline(TeamSpaceFolder folder, ReviewPage reviewPage)
    {
        this.folder = folder;
        var contractReader = new OpenApiContractReader();
        var teamFolder = new FileSystemTeamFolder(folder.Directory);
        var proposals = new InMemoryProposalStore();
        var gate = new DeliveryGate(
            new YamlRejectionFilter(),
            new PullRequestDescriptions(new TeamFolderPullRequestLanguages(teamFolder), new MessagesPullRequestWording(), reviewPage),
            new ParsedDeliveryChecks());
        inspect = new InspectContractUseCase(contractReader);
        generate = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new YamlApiExamplesWriter(),
            new SubmitProposalUseCase(proposals),
            new LoadAlgorithmCatalogUseCase(new RegisteredAlgorithmDeclarations()).Handle(new LoadAlgorithmCatalogQuery()),
            new DigestDrawSource());
        check = new CheckDeliveryUseCase(proposals, gate);
        coverage = new ReportOperationCoverageUseCase(proposals);
        export = new ExportDeliveryUseCase(proposals, gate, new ZipArchiveWriter());
    }

    public PipelineResult Run(ContractDocument contract, IReadOnlyList<Technique> techniques)
    {
        proposal = new ProposalId(Guid.NewGuid().ToString());
        var overview = inspect.Inspect(new InspectContractQuery(contract));
        generate.Generate(new GenerateExamplesCommand(proposal.Value, folder.TeamSpace, contract, techniques));
        return new PipelineResult(
            overview,
            coverage.Handle(new ReportOperationCoverageQuery(proposal, folder.TeamSpace, overview.Operations)),
            check.Handle(new CheckDeliveryQuery(proposal.Value, folder.TeamSpace)));
    }

    /// <summary>The checked files of the last run; refused with <see cref="DeliveryBlockedException"/> while a check fails.</summary>
    public DeliveryExportViewModel Export() => export.Handle(new ExportDeliveryQuery(proposal, folder.TeamSpace));
}
