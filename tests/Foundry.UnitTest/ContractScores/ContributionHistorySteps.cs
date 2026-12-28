// Bindings of contribution-history.feature, at the use-case level: a pass keeps what is added to each API (KeepContributionsUseCase) in
// the real files, and a person reads it on the page of the API (ReadContributionUseCase) or on its card (ReadContractScoresUseCase).
// What Foundry and Microcks hold is given: how it is counted is in contribution.feature.
using System.Globalization;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contributions;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

[Binding]
[Scope(Tag = "contribution-history")]
public sealed class ContributionHistorySteps : IDisposable
{
    private const string Minute = "dd/MM/yyyy HH:mm";

    private static readonly Share Half = new(1, 2);
    private static readonly Share Whole = new(2, 2);
    private static readonly Share Nothing = new(0, 0);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-contribution-history-");
    private readonly InstanceClock clock = new();
    private readonly Known apis = new();
    private readonly ContributionStore contributions;
    private readonly ScoreStore scores;
    private ContributionViewModel? read;
    private ContractScoresViewModel? cards;

    public ContributionHistorySteps()
    {
        contributions = new ContributionStore(new ApiDocumentFiles(shared.FullName, ContributionStore.Folder));
        scores = new ScoreStore(new ApiDocumentFiles(shared.FullName, ScoreStore.Folder));
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given("^(Claims API), de claims-team, dont une opération sur deux a un mock$")]
    [Given("^(Quotes API), de claims-team, arrive après la passe$")]
    public async Task AnApi(string api)
    {
        apis.Hold(api, InUse(Half, Nothing, sdk: false));
        await scores.WriteAsync(ScoreHistory.StartedBy(new KeptScore(
            new ScoreOrigin(new ScoredText(ApiIdentity.Of(api, "1.0"), "print"), new Scoring(ScoringGrid.Version, clock.Now)), new ContractAppraisal(new ContractScore(Basic, Basic), new ContractAdvice([], [])))), Stop);
    }

    [Given("^un mock répond pour chaque opération de Claims API$")]
    public void MockedWhole() => apis.Hold("Claims API", InUse(Whole, Nothing, sdk: false));

    [Given("^Claims API change de version, sans comparaison$")]
    public void AnotherVersion() => apis.Hold("Claims API", InUse(Half, new Share(0, 1), sdk: false));

    [Given("^Claims API n'a plus qu'une opération sur deux avec un mock, et gagne un dépôt SDK$")]
    public void AnSdkForAMock() => apis.Hold("Claims API", InUse(Half, Nothing, sdk: true));

    [Given("^une partie de Claims API ne se lit plus$")]
    public void ReadInPart() => apis.Hold("Claims API", null);

    [Given("^Broken API, de claims-team, dont la lecture échoue$")]
    public void Broken() => apis.Fail("Broken API");

    [Given("^une passe du catalogue le (.+)$")]
    public Task APass(string at)
    {
        clock.Now = DateTimeOffset.ParseExact(at, "dd/MM/yyyy à HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        return new KeepContributionsUseCase(apis, apis, contributions, clock).HandleAsync(new KeepContributionsCommand(PassId.New()), Stop);
    }

    [When("^une passe du catalogue le (.+) échoue en nommant (.+)$")]
    public async Task APassFails(string at, string api) => Assert.Equal(
        $"What Foundry and Microcks add to {api} could not be counted",
        Assert.Single((await Assert.ThrowsAsync<AggregateException>(() => APass(at))).InnerExceptions).Message);

    [Given(@"^(\d+) passes où le mock de Claims API apparaît et disparaît tour à tour$")]
    public async Task ManyPasses(int passes)
    {
        for (var pass = 1; pass <= passes; pass++)
        {
            apis.Hold("Claims API", InUse(pass % 2 == 0 ? Half : Whole, Nothing, sdk: false));
            await APass(clock.Now.AddMinutes(10).ToString("dd/MM/yyyy à HH:mm", CultureInfo.InvariantCulture));
        }
    }

    [When(@"^\S+, de (\S+), lit l'historique de l'apport de (.+)$")]
    public async Task SomeoneReads(string team, string api) =>
        read = await new ReadContributionUseCase(apis, contributions, apis, SignedInUser.MemberOf(team)).HandleAsync(new ReadContributionQuery(new ApiName(api)), Stop);

    [When(@"^\S+, de (\S+), lit les notes du catalogue$")]
    public async Task SomeoneReadsTheCards(string team) =>
        cards = await new ReadContractScoresUseCase(scores, contributions, apis, apis, SignedInUser.MemberOf(team)).HandleAsync(new ReadContractScoresQuery(), Stop);

    [Then("^elle lit ces mouvements :$")]
    public void Moves(Table expected) => Assert.Equal(
        expected.Rows.Select(row => (row["date"], row["avant"], row["après"], row["besoins"])),
        read!.Moves.Select(move => (move.At.ToString(Minute, CultureInfo.InvariantCulture), Written(move.From), Written(move.To),
            move.Needs is null ? "" : string.Join(", ", move.Needs.Select(need => $"{need.Need} {Written(need.From)} → {Written(need.To)}")))));

    [Then("^elle ne lit aucun mouvement$")]
    public void NoMove() => Assert.Empty(read!.Moves);

    [Then(@"^elle lit (\d+) mouvements$")]
    public void HowMany(int moves) => Assert.Equal(moves, read!.Moves.Count);

    [Then(@"^la carte de (.+) montre « \+(\d+) » sur (\d+)$")]
    public void OnTheCard(string api, int earned, int possible) => Assert.Equal(new PointsViewModel(earned, possible), Card(api).Contribution);

    [Then("^la carte de (.+) ne montre aucun apport$")]
    public void NotOnTheCard(string api) => Assert.Null(Card(api).Contribution);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static AudienceScore Basic => new([], new Readiness(new ReachedLevel(ReadinessLevel.Basic, []), null));

    private ApiScoreViewModel Card(string api) => cards!.Scores.Single(score => score.Api == api);

    private static string Written(PointsViewModel points) => $"{points.Earned} / {points.Possible}";

    private static ApiInUse InUse(Share mocked, Share changes, bool sdk) => new(
        new ContractInUse(new ExemplifiedOperations(mocked, new Share(0, 2)), new FollowedContract(new ComparedTraffic(null, Settled: false), changes)),
        new ApiTies(Owned: true, HasSdk: sdk));

    /// <summary>What the catalogue and the client generation tell of the APIs of claims-team.</summary>
    private sealed class Known : IScorableContracts, IApisInUse, IScoreReaders
    {
        private readonly Dictionary<string, Func<ApiInUse?>> held = [];

        public void Hold(string api, ApiInUse? used) => held[api] = () => used;

        public void Fail(string api) => held[api] = () => throw new InvalidOperationException("unreadable");

        public Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApiIdentity>>([.. held.Keys.Order(StringComparer.Ordinal).Select(api => ApiIdentity.Of(api, "1.0"))]);

        public Task<ScorableContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new NotSupportedException();

        public async Task<ApiInUse?> OfAsync(ApiName api, CancellationToken cancellationToken)
        {
            await Task.Yield();
            return held[api.Value]();
        }

        public Task<ScoreAccess> AccessAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult(teams.Contains(new TeamSpaceId("claims-team")) ? ScoreAccess.Criteria : ScoreAccess.Totals);

        public Task<IReadOnlyList<ApiName>> ReadableAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ApiName>>([.. held.Keys.Select(api => new ApiName(api))]);
    }
}
