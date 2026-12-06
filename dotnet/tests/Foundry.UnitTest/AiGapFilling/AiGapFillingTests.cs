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
    private int generations;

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
    public void TheJournalKeepsTheModelTheEngineSaysItUsedNotTheOneConfigured()
    {
        Generate(new Announcing(simulated, "gpt-dated-2026-11"), new InMemoryAiOutputs());

        Assert.Equal(["gpt-dated-2026-11"], journal.Calls(Space).Select(entry => entry.Call.Model));
    }

    [Fact]
    public void ASilentEngineLeavesNoOutputSoTheNextGenerationAsksAgain()
    {
        simulated.Silences(Copilot);
        var outputs = new InMemoryAiOutputs();

        Generate(simulated, outputs);
        Generate(simulated, outputs);

        Assert.Equal(2, simulated.Questions().Count);
        Assert.Equal(2, journal.Calls(Space).Count);
    }

    private void Generate(IAiEngineGateway engine, IAiOutputsGateway outputs)
    {
        generations++;
        new GenerateExamplesBuilder(teamFolder, contractReader, proposals)
            .WithAi(aiChoices, engine, journal)
            .WithOutputs(outputs)
            .Build()
            .Generate(new GenerateExamplesCommand("ai-model-" + generations, Space, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null))));
    }

    /// <summary>An engine that answers with the model it really used.</summary>
    private sealed class Announcing(IAiEngineGateway inner, string model) : IAiEngineGateway
    {
        public IReadOnlyList<EnabledEngine> Enabled() => inner.Enabled();

        public AiAnswer? Fill(AiQuestion question) => inner.Fill(question) is { } answer ? answer with { Model = model } : null;
    }
}
