using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.AiOutputReuse;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.AiGapFilling;

/// <summary>What the journal and the kept outputs say of an engine that names another model than the configured one, or says nothing.</summary>
public sealed class AiGapFillingTests
{
    private static readonly TeamSpaceId Space = new("claims-team");
    private static readonly AiProvider Copilot = new("copilot-cli");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine simulated = new();
    private readonly InMemoryAiUsageJournal journal = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();

    public AiGapFillingTests()
    {
        teamFolder.Configure(Space, "42");
        aiChoices.Choose(Space, Copilot);
        simulated.Enable(Copilot, "gpt-configured");
        simulated.Proposes("amount", "12.50");
        simulated.Proposes("motif", "\"Pare-brise brisé\"");
        var contract = ClaimsAiContracts.Claims(null);
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
    }

    [Fact]
    public async Task TheQueryAloneAsksNoAiAndKeepsNoCall()
    {
        var generation = new GenerateExamplesBuilder(teamFolder, contractReader).WithAi(aiChoices, simulated, journal).Build();

        await generation.ReadAsync(new GenerateExamplesQuery("read-only", Space, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null))), TestContext.Current.CancellationToken);

        Assert.Empty(simulated.Questions());
        Assert.Empty(journal.Calls(Space));
    }

    [Fact]
    public async Task TheCommandKeepsItsAnswersForTheQueryThatFollows()
    {
        var generation = new GenerateExamplesBuilder(teamFolder, contractReader).WithAi(aiChoices, simulated, journal).Build();
        var query = new GenerateExamplesQuery("filled", Space, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null)));

        await generation.HandleAsync(query, TestContext.Current.CancellationToken);
        await generation.ReadAsync(query, TestContext.Current.CancellationToken);

        Assert.Single(simulated.Questions());
        Assert.Single(journal.Calls(Space));
    }

    /// <summary>An engine that answers with the model it really used.</summary>
    private sealed class Announcing(IAiEngineGateway inner, string model) : IAiEngineGateway
    {
        public IReadOnlyList<EnabledEngine> Enabled() => inner.Enabled();

        public async ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken) =>
            await inner.FillAsync(question, cancellationToken) is { } answer ? answer with { Model = model } : null;
    }
}
