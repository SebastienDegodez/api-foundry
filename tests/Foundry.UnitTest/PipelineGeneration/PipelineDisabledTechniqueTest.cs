using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.BoundariesPartitions;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.EventExamples;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>The proposal of a pipeline run names the selected technique the team switched off (E1.12).</summary>
public sealed class PipelineDisabledTechniqueTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-pipeline-1170");
    private static readonly ProposalNote BoundaryValuesOff = new("DisabledTechnique", [Technique.BoundaryValues.Text]);

    [Fact]
    public async Task The_proposal_of_a_pipeline_run_names_the_technique_the_team_switched_off()
    {
        var contracts = new InMemoryContractReader();
        var document = OrderApiContract.Document();
        contracts.Prepare(document.Name, OrderApiContract.RestContract());

        Assert.Equal([BoundaryValuesOff], await NotesOfAsync(contracts, document, [Technique.BoundaryValues, Technique.Nominal]));
    }

    /// <summary>A message is designed at its bounds without being asked: a run that names no technique leaves them out all the same.</summary>
    [Fact]
    public async Task The_proposal_of_an_events_contract_names_the_technique_it_runs_by_default() =>
        Assert.Equal([BoundaryValuesOff], await NotesOfAsync(new GeneratedContractReader(new OpenApiContractReader()), OrdersEvents.Second(), []));

    private static async Task<IReadOnlyList<ProposalNote>> NotesOfAsync(
        IContractReaderGateway contracts, ContractDocument document, IReadOnlyList<Technique> techniques)
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(Payments, "4211");
        folder.SwitchOff(Payments, "boundary.values");
        var proposals = new InMemoryProposalRepository();
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices())),
            contracts,
            new RecordingApiExamplesWriter(),
            new SeededDrawSource(),
            new LoadAlgorithmCatalogUseCase(InMemoryAlgorithmDeclarations.OfTheCore()).Handle(new LoadAlgorithmCatalogQuery()));

        await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery(Proposal.Value, Payments, document, techniques), TestContext.Current.CancellationToken)
            .SubmittedIn(proposals, TestContext.Current.CancellationToken);

        var review = await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam)
            .HandleAsync(new RetrieveProposalQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        return review.Notes;
    }
}
