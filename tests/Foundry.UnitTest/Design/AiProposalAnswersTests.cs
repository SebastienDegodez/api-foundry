using Foundry.UnitTest.Authorization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.AiOutputReuse;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The answers of a generation are those of its own request (E1.7, §11 Audit): a regeneration whose AI fails shows no AI value
/// whatever older outputs are kept, and two requests for the same API, interleaved, each design from the answers they asked.
/// </summary>
public sealed class AiProposalAnswersTests
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly AiProvider Copilot = new("copilot-cli");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryAiUsageJournal journal = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly AiGeneration generation;

    public AiProposalAnswersTests()
    {
        teamFolder.Configure(Claims, "4211");
        aiChoices.Choose(Claims, Copilot);
        engine.Enable(Copilot, "gpt-4.1");
        engine.Proposes("amount", "120.00");
        engine.Proposes("motif", "\"Grêle\"");
        var contract = ClaimsAiContracts.Claims(null);
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
        generation = new GenerateExamplesBuilder(teamFolder, contractReader).WithAi(aiChoices, engine, journal).Build();
    }

    [Fact]
    public async Task ARegenerationWhoseAiAnswersNothingShowsNoAiValueEvenWithOlderOutputsKept()
    {
        await Generate("first", AiRegeneration.NotRequested);
        engine.Silences(Copilot);

        await Generate("regenerated", AiRegeneration.Requested);

        Assert.Equal("ai copilot-cli gpt-4.1", (await Value("first")).Origin());
        Assert.False((await Value("regenerated")).Origin().StartsWith("ai ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TwoInterleavedRequestsForTheSameApiEachDesignFromTheirOwnAnswers()
    {
        await Fill("a", AiRegeneration.NotRequested);
        engine.Proposes("amount", "999.00");
        await Fill("b", AiRegeneration.Requested);

        await Read("a");
        await Read("b");

        Assert.Equal("120.00", (await Value("a")).Value());
        Assert.Equal("999.00", (await Value("b")).Value());
    }

    private static GenerateExamplesQuery Query(string proposal) =>
        new(proposal, Claims, ClaimsAiContracts.Document(ClaimsAiContracts.Claims(null)));

    private async Task Generate(string proposal, AiRegeneration regeneration) =>
        await Submit(await generation.HandleAsync(Query(proposal), regeneration, TestContext.Current.CancellationToken));

    private async Task Fill(string proposal, AiRegeneration regeneration) =>
        await generation.FillAsync(Query(proposal), regeneration, TestContext.Current.CancellationToken);

    private async Task Read(string proposal) =>
        await Submit(await generation.ReadAsync(Query(proposal), TestContext.Current.CancellationToken));

    private async Task Submit(ProposedExamples draft) =>
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(draft.ToSubmission(), TestContext.Current.CancellationToken);

    private async Task<ValueProvenance> Value(string proposal) =>
        (await new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(new RetrieveProposalQuery(new ProposalId(proposal), Claims), TestContext.Current.CancellationToken))
            .Items.Where(item => item.Key.Operation == ClaimsAiContracts.Declare)
            .SelectMany(item => item.Values)
            .First(traced => traced.Path == "request.body.amount");
}
