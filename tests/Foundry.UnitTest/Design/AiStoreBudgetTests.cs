using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.AiOutputReuse;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The writes of the gap filling (the AI journal, then the AI outputs) get the time their store may wait for its lock, not the
/// few seconds of a shutdown budget: a slow store keeps its write, and a write its budget cuts is logged as not kept, the
/// generation completing as it did when the store failed.
/// </summary>
public sealed class AiStoreBudgetTests
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly AiProvider Copilot = new("copilot-cli");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly NamedWarnings warnings = new();

    public AiStoreBudgetTests()
    {
        teamFolder.Configure(Claims, "4211");
        aiChoices.Choose(Claims, Copilot);
        engine.Enable(Copilot, "gpt-4.1");
        engine.Proposes("amount", "120.00");
        engine.Proposes("motif", "\"Grêle\"");
        var contract = ClaimsAiContracts.Claims(null);
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
    }

    [Fact]
    public async Task AStoreSlowerThanTheShutdownBudgetButWithinItsPatienceStillKeepsItsWrite()
    {
        var outputs = new SlowOutputs(TimeSpan.FromSeconds(6));

        await FillAsync(new SlowJournal(TimeSpan.FromSeconds(6)), outputs, TestContext.Current.CancellationToken);

        Assert.Equal(1, outputs.Updates);
        Assert.Empty(warnings.Messages);
    }

    [Fact]
    public async Task AWriteOfTheOutputsItsBudgetCutsIsLoggedAsNotKeptAndTheGenerationCompletes()
    {
        await FillAsync(new InMemoryAiUsageJournal(), new SlowOutputs(null), TestContext.Current.CancellationToken);

        Assert.Equal(["OutputsNotKept"], warnings.Messages);
    }

    [Fact]
    public async Task AStopBeforeTheFirstWriteStillStopsTheCommand()
    {
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await FillAsync(new InMemoryAiUsageJournal(), new SlowOutputs(TimeSpan.Zero), stopped.Token));
    }

    private async Task FillAsync(IAiUsageJournalGateway journal, IAiOutputsGateway outputs, CancellationToken cancellationToken) =>
        await new GenerateExamplesBuilder(teamFolder, contractReader)
            .WithAi(aiChoices, engine, journal)
            .WithOutputs(outputs)
            .LoggingTo(warnings)
            .Build()
            .FillAsync(new GenerateExamplesQuery("budget", Claims, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null))), AiRegeneration.NotRequested, cancellationToken);
}
