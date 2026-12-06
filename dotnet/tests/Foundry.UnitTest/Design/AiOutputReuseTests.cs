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
/// the reuse itself are proven by ai-output-reuse.feature. Port of AiOutputReuseTest.java.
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
    public void AContractWithoutGapAsksNothingAndReadsNoOutput()
    {
        var store = new Store(false, false);
        var noGap = new RestContract(
            ApiIdentity.Of("Claims API", "0.9"),
            new ContractPaths(
                new ContractOperations(
                    [new ContractOperation(new OperationKey("GET /claims"), new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), null), new ResponseSpecifications([new ResponseSpecification("204", (DeclaredContent?)null)])))]),
                new UnresolvedReferences([])));

        Generate(noGap, store, new Journal(true));

        Assert.Empty(engine.Questions());
        Assert.Equal(0, store.Reads);
        Assert.Single(new RetrieveProposalUseCase(proposals).Handle(new RetrieveProposalQuery(new ProposalId(Proposal), Claims)).Items);
    }

    [Fact]
    public void AnUnreadableSkillIsLoggedWithItsFileAndTheAiIsStillAsked()
    {
        skills =
        [
            SkillReading.Unreadable(new SkillSource(new SkillPlace(SkillScope.Team, ".foundry/skills/broken/SKILL.md"), SkillVersion.AtCommit("a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4"))),
        ];

        Generate(ClaimsAiContracts.Claims(null), new Store(false, false), new Journal(true));

        Assert.Single(engine.Questions());
        Assert.Contains(
            warnings.Messages,
            warning => warning.Contains("left out of the generation", StringComparison.Ordinal) && warning.Contains(".foundry/skills/broken/SKILL.md", StringComparison.Ordinal));
    }

    [Fact]
    public void OutputsThatCannotBeReadAreAskedAgainWithAWarning()
    {
        Generate(ClaimsAiContracts.Claims(null), new Store(true, false), new Journal(true));

        Assert.Single(engine.Questions());
        Assert.Equal("120.00", Value(ClaimsAiContracts.Declare, "amount").Value());
        Assert.Contains(warnings.Messages, warning => warning.Contains("cannot be read", StringComparison.Ordinal));
    }

    [Fact]
    public void OutputsThatCannotBeKeptLeaveTheGenerationAsItIsWithAWarning()
    {
        Generate(ClaimsAiContracts.Claims(null), new Store(false, true), new Journal(true));

        Assert.Equal("ai copilot-cli gpt-4.1", Value(ClaimsAiContracts.Declare, "amount").Origin());
        Assert.Contains(warnings.Messages, warning => warning.Contains("cannot be kept", StringComparison.Ordinal));
    }

    [Fact]
    public void ACallTheJournalCannotKeepBringsNoAiValueAndWritesNoOutput()
    {
        var store = new Store(false, false);

        Generate(ClaimsAiContracts.Claims(null), store, new Journal(false));

        Assert.False(Value(ClaimsAiContracts.Declare, "amount").Origin().StartsWith("ai ", StringComparison.Ordinal));
        Assert.Equal(0, store.Writes);
        Assert.Contains(warnings.Messages, warning => warning.Contains("could not be journaled", StringComparison.Ordinal));
    }

    private void Generate(RestContract contract, IAiOutputsGateway store, IAiUsageJournalGateway journal)
    {
        contractReader.Prepare(ClaimsAiContracts.Document(contract).Name, contract);
        new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(teamFolder),
            contractReader,
            new EmptyWriter(),
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource(),
            new RetrieveAiChoiceUseCase(aiChoices),
            engine,
            journal,
            new RetrieveTeamSkillsUseCase(new Skills(() => skills)),
            store,
            warnings)
            .Generate(new GenerateExamplesCommand(Proposal, Claims, ClaimsAiContracts.Document(contract)));
    }

    private ValueProvenance Value(OperationKey operation, string field)
    {
        var path = "request.body." + field;
        return new RetrieveProposalUseCase(proposals).Handle(new RetrieveProposalQuery(new ProposalId(Proposal), Claims))
            .Items.Where(item => item.Key.Operation == operation)
            .SelectMany(item => item.Values)
            .First(traced => traced.Path == path);
    }

    private sealed class EmptyWriter : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => "";
    }

    private sealed class Skills(Func<List<SkillReading>> read) : ITeamSkillFilesGateway
    {
        public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId) => read();
    }

    /// <summary>The warnings of the gap filling, worded as the Java log lines were (the Java test listened to the logger).</summary>
    private sealed class RecordedWarnings : IGapFillingLog
    {
        internal List<string> Messages { get; } = [];

        public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason) =>
            Messages.Add("A skill of " + teamSpaceId.Value + " is left out of the generation: " + file + " (" + reason + ")");

        public void CallNotJournaled(TeamSpaceId teamSpaceId) =>
            Messages.Add("The AI call of " + teamSpaceId.Value + " could not be journaled: its answer is not used, the design stays without it");

        public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure) =>
            Messages.Add("The AI outputs of " + teamSpaceId.Value + " cannot be read, the AI is asked again: " + failure);

        public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure) =>
            Messages.Add("The AI outputs of " + teamSpaceId.Value + " cannot be kept, the next generation asks the AI again: " + failure);
    }

    /// <summary>A store of AI outputs that keeps nothing, and may fail to read or to write.</summary>
    private sealed class Store(bool unreadable, bool unwritable) : IAiOutputsGateway
    {
        internal int Reads { get; private set; }

        internal int Writes { get; private set; }

        public WrittenAiOutputs Written(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api)
        {
            Reads++;
            return unreadable ? throw new IOException("ai-outputs cannot be read") : WrittenAiOutputs.None();
        }

        public void Update(TeamSpaceId teamSpaceId, AiProvider provider, ApiIdentity api, Func<WrittenAiOutputs, WrittenAiOutputs> change)
        {
            Writes++;
            if (unwritable)
            {
                throw new IOException("ai-outputs cannot be written");
            }
        }
    }

    /// <summary>A journal that keeps every call, or none.</summary>
    private sealed class Journal(bool keeps) : IAiUsageJournalGateway
    {
        public bool Record(TeamSpaceId teamSpaceId, AiCalled call) => keeps;

        public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader) => true;

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => [];
    }
}
