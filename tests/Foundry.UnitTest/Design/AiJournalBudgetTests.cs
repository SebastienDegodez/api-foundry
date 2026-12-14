using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Time.Testing;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>A journal write its budget cuts is a call not journaled, as a store that failed: logged, no output written, the command completing.</summary>
public sealed class AiJournalBudgetTests
{
    [Fact]
    public async Task AJournalWriteItsBudgetCutsIsLoggedAsNotJournaledAndWritesNoOutput()
    {
        var space = new TeamSpaceId("claims-team");
        var provider = new AiProvider("copilot-cli");
        var teamFolder = new InMemoryTeamFolder();
        var aiChoices = new InMemoryTeamAiChoices();
        var engine = new SimulatedAiEngine();
        var contractReader = new InMemoryContractReader();
        var warnings = new NamedWarnings();
        var outputs = new SlowOutputs(TimeSpan.Zero);
        teamFolder.Configure(space, "4211");
        aiChoices.Choose(space, provider);
        engine.Enable(provider, "gpt-4.1");
        engine.Proposes("amount", "120.00");
        var contract = AiOutputReuse.ClaimsAiContracts.Claims(null);
        contractReader.Prepare(AiOutputReuse.ClaimsAiContracts.Document(contract).Name, contract);

        var clock = new FakeTimeProvider();
        var journal = new SlowJournal(null, clock);

        var filling = new GenerateExamplesBuilder(teamFolder, contractReader)
            .WithAi(aiChoices, engine, journal)
            .MeasuringWritesOn(clock)
            .WithOutputs(outputs)
            .LoggingTo(warnings)
            .Build()
            .FillAsync(new GenerateExamplesQuery("budget", space, AiOutputReuse.ClaimsAiContracts.Document(contract)), AiRegeneration.NotRequested, TestContext.Current.CancellationToken);
        await journal.Started;
        clock.Advance(WriteBudget.StoreWrite);
        await filling;

        Assert.Equal(["CallNotJournaled"], warnings.Messages);
        Assert.Equal(0, outputs.Updates);
    }
}
