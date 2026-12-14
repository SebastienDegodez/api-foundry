using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Time.Testing;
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
    private readonly FakeTimeProvider clock = new();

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
        var journal = new SlowJournal(TimeSpan.FromSeconds(6), clock);
        var outputs = new SlowOutputs(TimeSpan.FromSeconds(6), clock);

        var filling = FillAsync(journal, outputs, TestContext.Current.CancellationToken);
        await journal.Started;
        clock.Advance(TimeSpan.FromSeconds(6));
        await outputs.Started;
        clock.Advance(TimeSpan.FromSeconds(6));
        await filling;

        Assert.Equal(1, outputs.Updates);
        Assert.Empty(warnings.Messages);
    }

    [Fact]
    public async Task AWriteOfTheOutputsItsBudgetCutsIsLoggedAsNotKeptAndTheGenerationCompletes()
    {
        var outputs = new SlowOutputs(null, clock);

        var filling = FillAsync(new InMemoryAiUsageJournal(), outputs, TestContext.Current.CancellationToken);
        await outputs.Started;
        clock.Advance(WriteBudget.StoreWrite);
        await filling;

        Assert.Equal(["OutputsNotKept"], warnings.Messages);
    }

    [Fact]
    public async Task AStopBeforeTheFirstWriteStillStopsTheCommandBeforeAnyAiCall()
    {
        var journal = new InMemoryAiUsageJournal();
        var outputs = new SlowOutputs(TimeSpan.Zero);
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();

        var refused = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await FillAsync(journal, outputs, stopped.Token));

        Assert.Equal(stopped.Token, refused.CancellationToken);
        Assert.Empty(engine.Questions());
        Assert.Empty(journal.Calls(Claims));
        Assert.Equal(0, outputs.Updates);
    }

    [Fact]
    public async Task AStopThatArrivesWhileTheEngineAnswersStillJournalsTheCall()
    {
        var journal = new InMemoryAiUsageJournal();
        var outputs = new SlowOutputs(TimeSpan.Zero);
        using var stopped = new CancellationTokenSource();
        var stopping = new StoppingEngine(engine, stopped);

        // The command stops once the call is journaled and its outputs kept, when it keeps its answers for the proposal.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await FillAsync(journal, outputs, stopping, stopped.Token));

        Assert.True(stopped.IsCancellationRequested);
        Assert.Single(journal.Calls(Claims));
        Assert.Equal(1, outputs.Updates);
        Assert.Empty(warnings.Messages);
    }

    [Fact]
    public async Task AStopThatArrivesWhileTheEngineAnswersNeverLosesTheCallSilentlyWhenTheJournalBudgetCutsIt()
    {
        var journal = new SlowJournal(null, clock);
        using var stopped = new CancellationTokenSource();

        var filling = FillAsync(journal, new SlowOutputs(TimeSpan.Zero), new StoppingEngine(engine, stopped), stopped.Token);
        await journal.Started;
        clock.Advance(WriteBudget.StoreWrite);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await filling);

        Assert.Equal(["CallNotJournaled"], warnings.Messages);
    }

    /// <summary>An engine that answers, and a shutdown arrives while it does.</summary>
    private sealed class StoppingEngine(IAiEngineGateway inner, CancellationTokenSource stop) : IAiEngineGateway
    {
        public IReadOnlyList<EnabledEngine> Enabled() => inner.Enabled();

        public async ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken)
        {
            var answer = await inner.FillAsync(question, cancellationToken);
            await stop.CancelAsync();
            return answer;
        }
    }

    private Task FillAsync(IAiUsageJournalGateway journal, IAiOutputsGateway outputs, CancellationToken cancellationToken) =>
        FillAsync(journal, outputs, engine, cancellationToken);

    private async Task FillAsync(IAiUsageJournalGateway journal, IAiOutputsGateway outputs, IAiEngineGateway asked, CancellationToken cancellationToken) =>
        await new GenerateExamplesBuilder(teamFolder, contractReader)
            .WithAi(aiChoices, asked, journal)
            .MeasuringWritesOn(clock)
            .WithOutputs(outputs)
            .LoggingTo(warnings)
            .Build()
            .FillAsync(new GenerateExamplesQuery("budget", Claims, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null))), AiRegeneration.NotRequested, cancellationToken);
}
