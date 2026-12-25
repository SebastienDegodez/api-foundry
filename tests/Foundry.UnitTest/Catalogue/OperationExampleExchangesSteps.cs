// Bindings of operation-example-exchanges.feature: the request and the response of each example of an operation on its page,
// at the use-case level (EP-001-S22, FR-104, NFR-02). A pass of the projection (ProjectCatalogueUseCase, then
// ProjectApiExamplesUseCase and ProjectApiOperationsUseCase) lists acme-payments, keeps on its entry the examples a merged
// pull request delivered (the delivered examples journal of payments-team, written by the Given steps) and, beside its
// operations, the request and the response of each reviewed example Microcks imported, read from its messages by Test
// design (ImportedExampleRequestsOfDesign) and translated by the catalogue's adapter (TestDesignExampleRequests); Claire
// reads the page of refunds.create (ReadApiOperationUseCase). Microcks' messages and the stores of the catalogue are
// in-memory doubles (AGENTS.md: Foundry.UnitTest runs no container); the real Microcks is read by the integration tests. The clock
// is fixed at 2027-01-06 10:00 UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-example-exchanges")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationExampleExchangesSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string RefundsCreate = "refunds.create";
    private const string Journal = "delivered-examples.jsonl";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-example-exchanges-");
    private readonly CatalogueSources sources = new();
    private readonly MicrocksExampleMessages microcks = new();
    private readonly InstanceClock clock = new() { Now = new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero) };
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private ApiIdentity api = ApiIdentity.Of("acme-payments", "2.3.0");
    private string team = string.Empty;
    private int pullRequests;
    private ApiOperationViewModel? page;

    public OperationExampleExchangesSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
        projectExamples = new ProjectApiExamplesUseCase(
            sources, new ProposalMergedExamples(new MergedExampleList(new FileDeliveredExamplesJournal(shared.FullName), new InMemoryMicrocksReadings())));
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources,
            new TestDesignExampleRequests(new ImportedExampleRequestsOfDesign(microcks)));
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks$")]
    public void AnApiOfATeamImported(string name, string version, string owner)
    {
        (api, team) = (ApiIdentity.Of(name, version), owner);
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        var contract = $"{name}-{version}.yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
        Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
    }

    [Given(@"^« (\S+) » de refunds\.create, nominal, relu par (.+) le " + Day + " et livré$")]
    public void ANominalExampleReviewedAndDelivered(string example, string reviewer, string day) =>
        Deliver(example, reviewer, day + "T09:00:00Z", day + "T16:00:00Z", null, "nominal", "dictionary");

    [Given(@"^« (\S+) » de refunds\.create, erreur (\d{3}), relu par (.+) le " + Day + " et livré$")]
    public void AnErrorExampleReviewedAndDelivered(string example, string status, string reviewer, string day) =>
        Deliver(example, reviewer, day + "T09:00:00Z", day + "T16:00:00Z", status, "declared-error", "technique");

    [Given(@"^« (\S+) » de refunds\.create, nominal, relu par (.+) le " + Day + @" et livré, de technique « (\S+) » et de valeurs vues dans le trafic de recette$")]
    public void AnExampleOfTrafficValues(string example, string reviewer, string day, string technique) =>
        Deliver(example, reviewer, day + "T09:00:00Z", day + "T16:00:00Z", null, technique, "traffic");

    [Given(@"^« (\S+) » de refunds\.create livré après acceptation par la règle automatique de (\S+)$")]
    public void AnExampleOfTheTeamRule(string example, string owner)
    {
        Assert.Equal(team, owner);
        Deliver(example, "team rule", null, "2027-01-05T16:00:00Z", null, "nominal", "dictionary");
    }

    [Given(@"^Microcks a importé de « (\S+) » la requête (\{.*\}) et la réponse (\d{3}) (\{.*\})$")]
    public void MicrocksImportedTheExchangeOf(string example, string request, string status, string response) =>
        microcks.Import(api, new ImportedExampleMessage(
            "POST /refunds", example, ExampleRequestParameters.Of([]), new Dictionary<string, string> { ["Content-Type"] = "application/json" }, request)
        {
            ResponseStatus = status,
            ResponseBody = response,
        });

    [When(@"^Claire ouvre la page de refunds\.create$")]
    public async Task ClaireOpensThePage()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, clock), null, SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(api.Name, RefundsCreate), TestContext.Current.CancellationToken);
    }

    [Then(@"^l'exemple « (\S+) » montre la requête (\{.*\})$")]
    public void TheExampleShowsItsRequest(string example, string body)
    {
        var exchange = Assert.IsType<ExampleExchangeViewModel>(Shown(example).Exchange);
        Assert.Equal(body, exchange.Request);
    }

    [Then(@"^l'exemple « (\S+) » montre la réponse (\d{3}) (\{.*\})$")]
    public void TheExampleShowsItsResponse(string example, string status, string body)
    {
        var exchange = Assert.IsType<ExampleExchangeViewModel>(Shown(example).Exchange);
        Assert.Equal((status, body), (exchange.Status, exchange.Response));
    }

    [Then(@"^l'exemple « (\S+) » est une erreur de statut (\d{3})$")]
    public void TheExampleIsAnError(string example, string status) =>
        Assert.Equal(("error", status), (Shown(example).Kind, Shown(example).Status));

    [Then(@"^l'exemple « (\S+) » a pour faits la technique « (\S+) », la provenance « (\S+) » et le relecteur (.+) le " + Day + "$")]
    public void TheExampleHasItsFacts(string example, string technique, string origin, string reviewer, string day)
    {
        var shown = Shown(example);
        Assert.Equal(
            (technique, origin, reviewer, day),
            (shown.Technique, string.Join(", ", shown.Origins), shown.ReviewedBy, shown.ReviewedAt?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
        Assert.NotNull(shown.Exchange);
    }

    [Then(@"^aucune valeur de « (\S+) » ne figure sur la page$")]
    public void NoValueOfTheExampleIsOnThePage(string example)
    {
        var written = JsonSerializer.Serialize(page);
        var reviewed = Shown("remboursement-partiel").Exchange;
        Assert.NotNull(reviewed);
        var shared = Values(reviewed.Request).Concat(Values(reviewed.Response!)).ToHashSet();
        var imported = microcks.Of(api, example);
        var own = Values(imported.Body).Concat(Values(imported.ResponseBody)).Where(value => !shared.Contains(value)).ToList();
        Assert.NotEmpty(own);
        Assert.All(own, value => Assert.DoesNotContain(value, written, StringComparison.Ordinal));
    }

    [Then(@"^l'exemple « (\S+) » ne montre ni requête ni réponse$")]
    public void TheExampleShowsNoExchange(string example) => Assert.Null(Shown(example).Exchange);

    /// <summary>The values of the fields of a JSON body, as JSON.</summary>
    private static IEnumerable<string> Values(string body) => JsonNode.Parse(body)!.AsObject().Select(field => field.Value!.ToJsonString());

    /// <summary>The example of that name as the page of refunds.create shows it, reviewed or of the team's rule.</summary>
    private OperationExampleViewModel Shown(string example)
    {
        var operation = Assert.IsType<OperationPageViewModel>(page?.Operation);
        return Assert.Single(operation.Examples.Reviewed.Concat(operation.Examples.Automatic), shown => shown.Example == example);
    }

    /// <summary>An example of refunds.create delivered by a merged pull request of its own, in the journal of the team.</summary>
    private void Deliver(string example, string reviewer, string? reviewedAt, string mergedAt, string? status, string technique, string origin)
    {
        pullRequests++;
        var address = $"https://github.com/acme/payments-api/pull/{80 + pullRequests}";
        var opened = new JsonObject
        {
            ["line"] = "opened",
            ["api"] = api.Name.Value,
            ["version"] = api.Version.Value,
            ["operation"] = "POST /refunds",
            ["example"] = example,
            ["technique"] = technique,
            ["origins"] = new JsonArray(origin),
            ["reviewer"] = reviewer,
            ["openedAt"] = mergedAt,
            ["address"] = address,
            ["forge"] = "github",
            ["repository"] = "acme/payments-api",
            ["base"] = "main",
            ["head"] = $"foundry/proposal-{80 + pullRequests}",
            ["number"] = (80 + pullRequests).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["commit"] = new string('0', 38) + (10 + pullRequests).ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (reviewedAt is not null)
        {
            opened["reviewedAt"] = reviewedAt;
        }

        if (status is not null)
        {
            opened["status"] = status;
        }

        var settled = new JsonObject { ["line"] = "settled", ["address"] = address, ["state"] = "merged", ["settledAt"] = mergedAt };
        File.AppendAllLines(Path.Combine(shared.FullName, team, Journal), [opened.ToJsonString(), settled.ToJsonString()]);
    }
}
