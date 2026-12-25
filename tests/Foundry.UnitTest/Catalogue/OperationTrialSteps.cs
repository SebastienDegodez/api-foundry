// Bindings of operation-trial.feature: the trial of an operation on the mock of its API from its page, pre-filled by a
// reviewed example, at the use-case level (EP-001-S08, FR-104, FR-105). A pass of the projection (ProjectCatalogueUseCase,
// then ProjectApiExamplesUseCase and ProjectApiOperationsUseCase) lists acme-payments, keeps on its entry the examples
// a merged pull request delivered (the delivered examples journal of payments-team, written by the Given steps) and,
// beside its operations, the request of each example Microcks imported (IExampleRequestsGateway); Karim reads the page
// of refunds.create (ReadApiOperationUseCase) and tries an example on the mock (TryExampleOnMockUseCase). By the test
// placement rules of the repository (AGENTS.md: Foundry.UnitTest runs no container), Microcks — its imported APIs, the
// requests of its examples and its mocks — and the stores of the catalogue are in-memory doubles; the real Microcks is
// read and called by the integration tests. The page writes « mock injoignable » with the messages it serves
// (ui.operations.try.*): the steps read the same message. The clock is fixed at 2027-01-06 10:00 UTC.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-trial")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class OperationTrialSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string RefundsCreate = "refunds.create";
    private const string TeamRule = "team rule";
    private const string Journal = "delivered-examples.jsonl";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    /// <summary>The messages the page writes its trial with, in French.</summary>
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-operation-trial-");
    private readonly CatalogueSources sources = new();
    private readonly ImportedExampleRequests requests = new();
    private readonly MocksOfMicrocks mocks = new();
    private readonly InstanceClock clock = new() { Now = new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero) };
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private Uri microcks = new("https://microcks.acme.internal");
    private Uri mockAddress = new("https://microcks.acme.internal/rest/acme-payments/2.3.0");
    private ApiIdentity api = ApiIdentity.Of("acme-payments", "2.3.0");
    private string team = string.Empty;
    private int pullRequests;
    private ApiOperationViewModel? page;
    private (string Example, string Amount, string Currency)? chosen;
    private MockAnswerViewModel? answer;
    private Exception? refusal;

    public OperationTrialSteps()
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
            requests);
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks, dont le mock est à l'adresse « (\S+) »$")]
    public void AnApiOfATeamImportedAndMocked(string name, string version, string owner, string address)
    {
        (api, team) = (ApiIdentity.Of(name, version), owner);
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        var contract = $"{name}-{version}.yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
        microcks = MicrocksOf(address);
        mockAddress = new Uri(address);
        Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
    }

    [Given(@"^« (\S+) » de refunds\.create relu par (.+) le " + Day + " et livré$")]
    public void AnExampleReviewedAndDelivered(string example, string reviewer, string day) =>
        Deliver(example, reviewer, day + "T09:00:00Z", day + "T16:00:00Z");

    [Given(@"^« (\S+) » de refunds\.create livré après acceptation par la règle automatique de (\S+), marqué « (.+) »$")]
    public void AnExampleOfTheTeamRule(string example, string owner, string mark)
    {
        Assert.Equal(team, owner);
        Assert.Contains(mark, French.Raw("ui.operations.examples.automatic"), StringComparison.Ordinal);
        Deliver(example, TeamRule, null, clock.Now.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Given(@"^Microcks a importé la requête de « (\S+) » : paymentId (\S+), amount (\d+), currency (\S+)$")]
    public void MicrocksImportedTheRequestOf(string example, string paymentId, string amount, string currency) =>
        requests.Import(api, new ImportedExampleRequest(
            "POST /refunds", example, "POST", "/refunds", string.Empty,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            $$"""{"paymentId":"{{paymentId}}","amount":{{amount}},"currency":"{{currency}}"}"""));

    [Given(@"^le mock d'\S+ répond à « (\S+) » (.+)$")]
    public void TheMockAnswers(string example, string answered) =>
        mocks.Answer(mockAddress, requests.Of(api, example), MockAnswerOf(answered));

    [Given(@"^le mock d'\S+ ne répond pas$")]
    public void TheMockDoesNotAnswer() => mocks.Stop(mockAddress);

    [Given(@"^Karim a choisi sur la page de refunds\.create l'exemple relu « (\S+) », qui pré-remplit l'essai avec amount (\d+) \(entier en centimes\) et currency (\S+)$")]
    public async Task KarimChoseAReviewedExample(string example, string amount, string currency)
    {
        await OpenThePage();
        chosen = (example, amount, currency);
    }

    [When(@"^Karim ouvre la liste des exemples proposés pour l'essai de refunds\.create$")]
    [When(@"^Karim ouvre le panneau « Essayer » de refunds\.create$")]
    public async Task KarimOpensTheTrial() => await OpenThePage();

    [When(@"^Karim clique « Essayer »$")]
    public async Task KarimTries()
    {
        var trying = new TryExampleOnMockUseCase(sources, sources, microcks, mocks, SignedInUser.MemberOf());
        try
        {
            answer = await trying.HandleAsync(
                new TryExampleOnMockQuery(api.Name, RefundsCreate, chosen!.Value.Example), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not OperationCanceledException)
        {
            refusal = refused;
        }
    }

    [Then(@"^« (\S+) » est proposé$")]
    public void TheExampleIsOffered(string example) =>
        Assert.Contains(example, Trial().Examples.Select(offered => offered.Example));

    [Then(@"^« (\S+) » n'est pas proposé$")]
    public void TheExampleIsNotOffered(string example)
    {
        Assert.NotEmpty(Trial().Examples);
        Assert.DoesNotContain(example, Trial().Examples.Select(offered => offered.Example));
    }

    [Then(@"^la cible affichée est l'adresse du mock d'\S+ « (\S+) »$")]
    public void TheTargetShownIs(string address) => Assert.Equal(address, Trial().Target);

    [Then(@"^aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main$")]
    public void NoOtherTargetIsOffered()
    {
        var trial = Trial();
        Assert.NotEmpty(trial.Examples);
        Assert.Equal([trial.Target], AbsoluteAddress().Matches(JsonSerializer.Serialize(trial)).Select(found => found.Value).Distinct());
        Assert.All(trial.Examples, offered => Assert.StartsWith("/", offered.Request.Path, StringComparison.Ordinal));
        Assert.All(trial.Examples, offered => Assert.DoesNotContain("//", offered.Request.Path, StringComparison.Ordinal));
    }

    [Then(@"^la page indique pour cible l'adresse du mock d'\S+ « (\S+) »$")]
    public void ThePageTellsTheTarget(string address)
    {
        Assert.Equal(address, Trial().Target);
        var prefilled = Assert.Single(Trial().Examples, offered => offered.Example == chosen!.Value.Example).Request;
        var body = JsonNode.Parse(prefilled.Body)!;
        Assert.Equal((chosen!.Value.Amount, chosen.Value.Currency), (body["amount"]!.ToJsonString(), (string?)body["currency"]));
    }

    [Then(@"^la page montre la réponse renvoyée par le mock, telle quelle : (.+)$")]
    public void ThePageShowsTheAnswerOfTheMock(string answered)
    {
        Assert.Null(refusal);
        Assert.NotNull(answer);
        var expected = MockAnswerOf(answered);
        Assert.Equal((expected.Status, expected.MediaType, expected.Body), (answer.Status, answer.MediaType, answer.Body));
        var body = JsonNode.Parse(answer.Body)!.AsObject();
        Assert.Equal(Facts(answered), body.Select(field => (field.Key, (string?)field.Value)).ToList());
    }

    /// <summary>The trial failed on the mock out of reach, and the page words it with <c>ui.operations.try.unreachable</c>.</summary>
    [Then(@"^la page affiche « (mock injoignable) »$")]
    public void ThePageShowsTheMockUnreachable(string unreachable)
    {
        Assert.IsType<MockUnreachableException>(refusal);
        Assert.Equal(unreachable, French.Raw("ui.operations.try.unreachable"));
    }

    [Then(@"^aucune réponse n'est affichée$")]
    public void NoAnswerIsShown() => Assert.Null(answer);

    /// <summary>A pass of the projection: the catalogue, the examples delivered of each API, the operations of each API and the requests of their examples.</summary>
    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private async Task OpenThePage()
    {
        await Pass();
        page = await new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, clock), microcks, SignedInUser.MemberOf())
            .HandleAsync(new ReadApiOperationQuery(api.Name, RefundsCreate), TestContext.Current.CancellationToken);
    }

    /// <summary>The trial the page of refunds.create offers; the examples the page shows reviewed name the failure when it offers none.</summary>
    private OperationTrialViewModel Trial()
    {
        var operation = Assert.IsType<OperationPageViewModel>(page?.Operation);
        Assert.True(operation.Trial is not null,
            "the page of refunds.create offers no trial on the mock; its reviewed examples: " + string.Join(", ", operation.Examples.Reviewed.Select(reviewed => reviewed.Example)));
        return operation.Trial;
    }

    /// <summary>
    /// An example of refunds.create delivered by a merged pull request of its own, in the delivered examples journal of
    /// the team: reviewed by a person at <paramref name="reviewedAt"/>, or accepted by the team's rule (none).
    /// </summary>
    private void Deliver(string example, string reviewer, string? reviewedAt, string mergedAt)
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
            ["technique"] = "nominal",
            ["origins"] = new JsonArray("dictionary"),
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

        var settled = new JsonObject { ["line"] = "settled", ["address"] = address, ["state"] = "merged", ["settledAt"] = mergedAt };
        File.AppendAllLines(Path.Combine(shared.FullName, team, Journal), [opened.ToJsonString(), settled.ToJsonString()]);
    }

    /// <summary>The answer of the mock as a step words it: a refund and its status, or an error and its code.</summary>
    private static MockAnswer MockAnswerOf(string answered) => new(
        Refund().IsMatch(answered) ? 201 : 422,
        "application/json",
        new JsonObject(Facts(answered).Select(fact => KeyValuePair.Create(fact.Field, (JsonNode?)fact.Value))).ToJsonString());

    /// <summary>The fields of the body of the answer a step words: the refund rf_1042 and its status, or the code of an error.</summary>
    private static List<(string Field, string? Value)> Facts(string answered) =>
        Refund().Match(answered) is { Success: true } refund
            ? [("id", refund.Groups[1].Value), ("status", refund.Groups[2].Value)]
            : [("error", Error().Match(answered).Groups[1].Value)];

    /// <summary>The Microcks of an address of mock: the address without <c>/rest/{api}/{version}</c>.</summary>
    private Uri MicrocksOf(string address)
    {
        var path = "/rest/" + api.Name.Value + "/" + api.Version.Value;
        return address.EndsWith(path, StringComparison.Ordinal)
            ? new Uri(address[..^path.Length])
            : throw new ArgumentException("the address of the mock ends with " + path, nameof(address));
    }

    [GeneratedRegex(@"^le remboursement (\S+) au statut « (.+) »$")]
    private static partial Regex Refund();

    [GeneratedRegex(@"^l'erreur « (.+) »$")]
    private static partial Regex Error();

    [GeneratedRegex(@"https?://[^""\s]+")]
    private static partial Regex AbsoluteAddress();
}
