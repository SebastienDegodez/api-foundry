// Bindings of contribution-followed.feature: what Foundry follows of an API between its versions and its clients. The traffic and the
// comparisons are given as the pass of the catalogue reads them; the operations, the SDK repositories and the pipelines revoked are kept
// in the real files.
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

public sealed partial class ContributionSteps
{
    private const string DayAndTime = "dd/MM/yyyy à HH:mm";

    private readonly List<VersionComparison> compared = [];
    private VersionComparisons comparisons = VersionComparisons.None;
    private TrafficDivergences traffic = TrafficDivergences.NotObserved;

    [Given(@"^le trafic de Claims API comparé le (.+) montre (\d+) écarts?, dont (\d+) acceptés?$")]
    public void ComparedTraffic(string at, int found, int accepted) =>
        traffic = TrafficDivergences.Of(new DivergenceCounts(found, 0, accepted), DateTimeOffset.ParseExact(at, DayAndTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

    [Given("^plus aucun trafic de Claims API dans la fenêtre$")]
    public void NoTrafficLeft() => traffic = TrafficDivergences.NotObserved;

    [Given("^une partie des compteurs ou des décisions du trafic est illisible$")]
    public void TrafficReadInPart() => traffic = traffic.ReadInPart();

    [Given(@"^Foundry a comparé la version (\S+) à la (\S+), puis elle est fusionnée$")]
    public void ComparedThenMerged(string proposed, string current) =>
        compared.Add(Comparison(current, proposed).MergedOn(MergedAt.AddMinutes(compared.Count)));

    [Given(@"^Foundry compare la version (\S+), encore proposée, à la (\S+)$")]
    public void ComparedStillProposed(string proposed, string current) => compared.Add(Comparison(current, proposed));

    [Given(@"^une passe où Microcks sert aussi Claims API (\S+)$")]
    public Task APassWithAnotherVersion(string version) => PassOverAsync(Entry(version, ApiProtocol.Rest, ApiOwner.Of([ClaimsTeam])), entry);

    [Given("^toutes les propositions sont closes, seules les comparaisons gardées restent$")]
    public void ProposalsClosed()
    {
        compared.Clear();
        compared.AddRange(comparisons.Where(comparison => comparison.IsMerged()));
    }

    [Given(@"^le dépôt SDK (\S+) sur (GitHub|Azure DevOps) est donné à (.+)$")]
    public Task GivenSdk(string repository, string forge, string api) => sdks.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), Sdk(repository, forge, api, MergedAt.AddDays(-1)), Stop);

    [Given(@"^le dépôt SDK (\S+) sur (GitHub|Azure DevOps) est donné de nouveau à (.+)$")]
    public Task GivenSdkAgain(string repository, string forge, string api) => sdks.GiveAgainAsync(new SdkRepositoryId(Guid.NewGuid()), Sdk(repository, forge, api, MergedAt.AddDays(1)), Stop);

    [Given(@"^la pipeline du dépôt SDK (\S+) est révoquée$")]
    public async Task RevokedSdk(string repository)
    {
        var access = (await sdks.ReadAsync(Stop)).All.Single(sdk => sdk.Repository.Value == repository);
        var pipeline = new PipelineAccess(access.Target.Api, access.Repository);
        await pipelines.RecordAsync(new RoleDecisionId(Guid.NewGuid()), held => held.With([new SdkPipeline(pipeline, null)]).Revoke(pipeline, new RoleTrace("Thomas", MergedAt)), Stop);
    }

    [Given("^les pipelines révoquées ne se lisent plus$")]
    public void RevocationsUnreadable() => AppendTorn(".access", "trusted-pipelines.jsonl");

    [Given("^une ligne des dépôts SDK est tronquée$")]
    public void SdksReadInPart() => AppendTorn(".client-generation", "sdk-repositories.jsonl");

    [Given("^les opérations de Claims API gardées avant que le trafic ne compte$")]
    public async Task KeptBefore()
    {
        var kept = (await operations.ReadAsync(entry.Api.Identity, Stop))!;
        await operations.WriteAsync(entry.Api.Identity, kept with { Compared = null, ChangesTold = null }, await operations.TrafficOfAsync(entry.Api.Identity, Stop) ?? new OperationsTraffic(MergedAt, []), [], Stop);
    }

    [Then(@"^son apport est de (\d+) points sur (\d+)$")]
    public void TheTotalOutOf(int earned, int possible) => Assert.Equal((earned, possible), (Read.Earned, Read.Possible));

    [Then(@"^le besoin (\S+) a (\d+ / \d+)$")]
    public void OneNeed(string need, string points) => Assert.Equal(points, Read.Needs!.Where(read => read.Need == need).Select(read => $"{read.Earned} / {read.Possible}").Single());

    [Then(@"^le besoin (\S+) n'est pas compté$")]
    public void NotCounted(string need) => Assert.DoesNotContain(Read.Needs!, read => read.Need == need);

    [Then("^son dernier trafic comparé date du (.+)$")]
    public void TrafficDate(string at) => Assert.Equal(at, Read.TrafficComparedAt?.ToString(DayAndTime, CultureInfo.InvariantCulture));

    [Then("^aucun trafic n'a été comparé$")]
    public void NoTrafficDate() => Assert.Null(Read.TrafficComparedAt);

    private void AppendTorn(string folder, string file)
    {
        Directory.CreateDirectory(Path.Combine(shared.FullName, folder));
        File.AppendAllText(Path.Combine(shared.FullName, folder, file), "{ torn\n");
    }

    private static SdkRepository Sdk(string repository, string forge, string api, DateTimeOffset at) =>
        new SdkRepository(new SdkTarget(new ApiName(api), ClientLanguage.CSharp), new RepositoryName(forge == "GitHub" ? Forge.GitHub : Forge.AzureDevOps, repository))
            .GivenBy(new SdkGift("Thomas", at));

    private VersionComparison Comparison(string current, string proposed)
    {
        var number = compared.Count + 1;
        return new VersionComparison(
            new ComparisonSubject(new ApiName("Claims API"), new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, "claims/claims-api"), new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/claims/claims-api/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)),
                    new ComparisonPrint(new OperationsPrint("print-" + current), new OperationsPrint("print-" + proposed))),
                new ComparisonFindings(ComparisonState.ProposedAt(MergedAt.AddHours(number)), ChangedOperations.Of([]))));
    }
}
