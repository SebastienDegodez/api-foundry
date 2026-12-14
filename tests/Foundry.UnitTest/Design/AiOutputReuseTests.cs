using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.AiGapFilling;
using Foundry.UnitTest.AiOutputReuse;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// What the reuse of the AI outputs does when its store or the journal fails, or when there is nothing to ask (E1.7, §11
/// Audit): the generation always completes, a failure is logged, and an AI value never comes without its trace. Outcomes of
/// the reuse itself are proven by ai-output-reuse.feature.
/// </summary>
public sealed class AiOutputReuseTests
{
    private static readonly TeamSpaceId Claims = new("claims-team");
    private const string Proposal = "ai-output-reuse";

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly RecordedWarnings warnings = new();
    private List<SkillReading> skills = [];

    public AiOutputReuseTests()
    {
        teamFolder.Configure(Claims, "4211");
        aiChoices.Choose(Claims, new AiProvider("copilot-cli"));
        engine.Enable(new AiProvider("copilot-cli"), "gpt-4.1");
        engine.Proposes("amount", "120.00");
        engine.Proposes("motif", "\"Grêle\"");
    }

    [Fact]
    public async Task AContractWithoutGapAsksNothingAndReadsNoOutput()
    {
        var store = new Store(false, false);
        var noGap = new RestContract(
            ApiIdentity.Of("Claims API", "0.9"),
            new ContractPaths(
                new ContractOperations(
                    [new ContractOperation(new OperationKey("GET /claims"), new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), null), new ResponseSpecifications([ContentResponse.Of("204", null)])))]),
                new UnresolvedReferences([])));

        await Generate(noGap, store, new Journal(true));

        Assert.Empty(engine.Questions());
        Assert.Equal(0, store.Reads);
        Assert.Single((await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(new ProposalId(Proposal), Claims), TestContext.Current.CancellationToken)).Items);
    }

    [Fact]
    public async Task AnUnreadableSkillIsLoggedWithItsFileAndTheAiIsStillAsked()
    {
        skills =
        [
            SkillReading.Unreadable(new SkillSource(new SkillPlace(SkillScope.Team, ".foundry/skills/broken/SKILL.md"), SkillVersion.AtCommit("a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4"))),
        ];

        await Generate(ClaimsAiContracts.Claims(null), new Store(false, false), new Journal(true));

        Assert.Single(engine.Questions());
        Assert.Contains("SkillLeftOut .foundry/skills/broken/SKILL.md", warnings.Messages);
    }

    [Fact]
    public async Task OutputsThatCannotBeReadAreAskedAgainWithAWarning()
    {
        await Generate(ClaimsAiContracts.Claims(null), new Store(true, false), new Journal(true));

        Assert.Single(engine.Questions());
        Assert.Equal("120.00", (await Value(ClaimsAiContracts.Declare, "amount")).Value());
        Assert.Contains("OutputsNotReadable", warnings.Messages);
    }

    [Fact]
    public async Task OutputsThatCannotBeKeptLeaveTheGenerationAsItIsWithAWarning()
    {
        await Generate(ClaimsAiContracts.Claims(null), new Store(false, true), new Journal(true));

        Assert.Equal("ai copilot-cli gpt-4.1", (await Value(ClaimsAiContracts.Declare, "amount")).Origin());
        Assert.Contains("OutputsNotKept", warnings.Messages);
    }

    [Fact]
    public async Task ACallTheJournalCannotKeepBringsNoAiValueAndWritesNoOutput()
    {
        var store = new Store(false, false);

        await Generate(ClaimsAiContracts.Claims(null), store, new Journal(false));

        Assert.False((await Value(ClaimsAiContracts.Declare, "amount")).Origin().StartsWith("ai ", StringComparison.Ordinal));
        Assert.Equal(0, store.Writes);
        Assert.Contains("CallNotJournaled", warnings.Messages);
    }

    private async Task Generate(RestContract contract, IAiOutputsGateway store, IAiUsageJournalGateway journal)
    {
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
        await new GenerateExamplesBuilder(teamFolder, contractReader, proposals)
            .WithAi(aiChoices, engine, journal)
            .WithSkills(new Skills(() => skills))
            .WithOutputs(store)
            .LoggingTo(warnings)
            .Build()
            .HandleAsync(new GenerateExamplesCommand(Proposal, Claims, ClaimsAiContracts.Document(contract)), TestContext.Current.CancellationToken);
    }

    private async Task<ValueProvenance> Value(OperationKey operation, string field)
    {
        var path = "request.body." + field;
        return (await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(new ProposalId(Proposal), Claims), TestContext.Current.CancellationToken))
            .Items.Where(item => item.Key.Operation == operation)
            .SelectMany(item => item.Values)
            .First(traced => traced.Path == path);
    }

    private sealed class Skills(Func<List<SkillReading>> read) : ITeamSkillFilesGateway
    {
        public ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(SkillsOf(teamSpaceId));

        public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => read();
    }

    /// <summary>The warnings of the gap filling: which one was logged, and the file of a skill left out.</summary>
    private sealed class RecordedWarnings : IGapFillingLog
    {
        internal List<string> Messages { get; } = [];

        public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason) =>
            Messages.Add(nameof(SkillLeftOut) + " " + file);

        public void CallNotJournaled(TeamSpaceId teamSpaceId) => Messages.Add(nameof(CallNotJournaled));

        public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure) => Messages.Add(nameof(OutputsNotReadable));

        public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure) => Messages.Add(nameof(OutputsNotKept));
    }

    /// <summary>A store of AI outputs that keeps nothing, and may fail to read or to write.</summary>
    private sealed class Store(bool unreadable, bool unwritable) : IAiOutputsGateway
    {
        internal int Reads { get; private set; }

        internal int Writes { get; private set; }

        private WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api)
        {
            Reads++;
            return unreadable ? throw new IOException("ai-outputs cannot be read") : WrittenAiOutputs.None();
        }

        private void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
        {
            Writes++;
            if (unwritable)
            {
                throw new IOException("ai-outputs cannot be written");
            }
        }

        public ValueTask<WrittenAiOutputs> WrittenAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Written(teamSpaceId, provider, api));

        public ValueTask UpdateAsync(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change, CancellationToken cancellationToken)
        {
            Update(teamSpaceId, provider, api, change);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>A journal that keeps every call, or none.</summary>
    private sealed class Journal(bool keeps) : IAiUsageJournalGateway
    {
        private bool Record(TeamSpaceId teamSpaceId, AiCalled call) => keeps;

        public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader) => true;

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];

        public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken) => ValueTask.FromResult(Record(teamSpaceId, call));

        public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId, since, reader));

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());
    }
}
