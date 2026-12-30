// Bindings of agent-findings.feature, on the state of ContractScoreSteps: the findings are read in the scores the passes kept. What the audit
// found is given here; that it is what the audit cites is proven by OwnedAuditListsTests.
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.ContractScores;

public sealed partial class ContractScoreSteps
{
    private readonly RulesFound audited = new();
    private AgentFindingsViewModel? findings;

    [Given(@"^l'audit de (.+ API) (\S+) a trouvé « (\S+) »$")]
    public void AuditedWith(string name, string version, string rule) => audited.Rules[ApiIdentity.Of(name, version)] = new HashSet<string> { rule };

    [When(@"^\S+, de (\S+), lit les constats pour les agents de (\S+)$")]
    public async Task SomeoneReadsTheAgentFindings(string team, string space)
    {
        findings = null;
        refusal = await Record.ExceptionAsync(async () => findings = await new ListAgentFindingsUseCase(
                new AsADatabase(scores), Published(), new CatalogueTeamApis(new TeamSpaceApis(sources)), new GovernedAuditedDefects(audited), SignedInUser.MemberOf(team))
            .HandleAsync(new ListAgentFindingsQuery(new TeamSpaceId(space)), Stop));
    }

    [Then(@"^elle lit ces constats sur (.+ API) (\S+) :$")]
    public void TheAgentFindings(string name, string version, Table criteria) =>
        Assert.Equal(string.Join('\n', criteria.Header.Concat(criteria.Rows.Select(row => row[0])).Select(criterion => $"{name} {version} {criterion}")),
            string.Join('\n', Findings.Select(finding => $"{finding.ApiName} {finding.ApiVersion} {finding.Criterion}")));

    [Then("^elle lit les constats de ces API, dans cet ordre : « (.+) », « (.+) », « (.+) »$")]
    public void TheOrderOfTheApis(string first, string second, string third) =>
        Assert.Equal([first, second, third], Findings.Select(finding => finding.ApiName).Distinct());

    [Then("^« (\\S+) » manque à (\\d+) endroits? : « (.+) »$")]
    public void ThePlaces(string criterion, int count, string first)
    {
        var finding = Assert.Single(Findings, finding => finding.Criterion == criterion);
        Assert.Equal((count, first), (finding.Count, finding.Places[0]));
    }

    [Then("^elle ne lit pas de constat « (\\S+) »$")]
    public void NotFound(string criterion) => Assert.DoesNotContain(criterion, Findings.Select(finding => finding.Criterion));

    [Then("^elle lit un constat « (\\S+) »$")]
    public void Found(string criterion) => Assert.Contains(criterion, Findings.Select(finding => finding.Criterion));

    [Then("^(?:il|elle) ne lit aucun constat$")]
    public void NothingFound() => Assert.Empty(Findings);

    [Then("^les constats lui sont refusés$")]
    public void FindingsRefused() => Assert.IsType<NotATeamSpaceMemberException>(refusal);

    private IReadOnlyList<AgentFindingViewModel> Findings => Assert.IsType<AgentFindingsViewModel>(findings).Findings;

    /// <summary>The real store, whose scores come in another order than the one asked, as a database may give them.</summary>
    private sealed class AsADatabase(ScoreStore scores) : IKeptScoresGateway
    {
        public Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken) => scores.OfAsync(api, cancellationToken);

        public async Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
            [.. (await scores.LastOfAsync(apis, cancellationToken)).Reverse()];
    }

    private sealed class RulesFound : IAuditedRules
    {
        public Dictionary<ApiIdentity, IReadOnlySet<string>> Rules { get; } = [];

        public ValueTask<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>> FoundInAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyDictionary<ApiIdentity, IReadOnlySet<string>>>(Rules);
    }
}
