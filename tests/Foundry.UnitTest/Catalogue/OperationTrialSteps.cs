using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of operation-trial.feature: the trial of an operation on the mock of its API from its page, pre-filled by an
// example a person reviewed, at the use-case level (EP-001-S08, FR-104, FR-105). A pass of the projection
// (ProjectCatalogueUseCase, then ProjectApiExamplesUseCase and ProjectApiOperationsUseCase) lists each API, keeps on its entry
// the examples a merged pull request delivered (the delivered examples journal of payments-team) and the operations its
// contract describes, with the request of each reviewed example Microcks imported (IExampleRequestsGateway); Karim reads the
// page of the operation and its trial (ReadApiOperationUseCase), then tries the example he chose on the mock
// (TryExampleOnMockUseCase), which relays it to the mock of the API and nowhere else. By the test placement rules of the
// repository (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings of the instance and the stores of the
// catalogue are the in-memory doubles of CatalogueSources, the requests Microcks imported those of ImportedExampleRequests and
// its mocks those of MocksOfMicrocks; the delivered examples journal is the file journal of payments-team, a copy of the
// reference journal of tests/Resources/reference/mock-trial, which the Given steps read back to check it holds what they
// state. The real Microcks runs in the walking skeleton of Foundry.IntegrationTest (OperationTrialApiTest). The page writes
// « mock injoignable » with the message it serves (ui.operations.try.unreachable): the steps read the same message. The
// clock is fixed at 2027-01-06 10:00 UTC, after every delivery of the journal; the days are read in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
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
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-trial")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class OperationTrialSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string TeamRule = "team rule";
    private const string Journal = "delivered-examples.jsonl";
    private const string RefundsCreate = "refunds.create";

    /// <summary>refunds.create as the contract of acme-payments declares it: <c>POST /refunds</c>, a JSON body.</summary>
    private static readonly OperationKey RefundsCreateKey = new("POST /refunds");

    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "mock-trial");

    /// <summary>The messages the page writes its trial with, in French.</summary>
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-operation-trial-");
    private readonly CatalogueSources sources = new();
    private readonly ImportedExampleRequests requests = new();
    private readonly MocksOfMicrocks mocksOfMicrocks = new();
    private readonly InstanceClock clock = new() { Now = new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero) };
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private string api = string.Empty;
    private string version = string.Empty;
    private string team = string.Empty;
    private string mockAddress = string.Empty;
    private Uri microcks = new("https://microcks.acme.internal");
    private string chosen = string.Empty;
    private ApiOperationViewModel? page;
    private MockAnswerViewModel? answer;
    private Exception? refusal;

    public OperationTrialSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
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
            sources, new ProposalMergedExamples(new MergedExampleList(new FileDeliveredExamplesJournal(shared.FullName))));
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions())), sources, sources,
            requests);
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks, dont le mock est à l'adresse « (\S+) »$")]
    public void AnApiOfATeamImportedMockedAt(string name, string apiVersion, string owner, string address)
    {
        (api, version, team, mockAddress) = (name, apiVersion, owner, address);
        microcks = MicrocksOf(address, name, apiVersion);
        var identity = ApiIdentity.Of(name, apiVersion);
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(identity, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        var contract = $"{name}-{apiVersion}.yaml";
        sources.Hold(identity, new ContractDocument(contract, File.ReadAllText(Path.Combine(Reference, contract))));
        var folder = Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
        File.Copy(Path.Combine(Reference, owner, Journal), Path.Combine(folder.FullName, Journal));
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, relu par (\S+) le " + Day + " et livré, que Microcks a importé avec (.+)$")]
    public void ANominalExampleReviewedAndImported(string example, string reviewer, string day, string values) =>
        AnExampleReviewedAndImported(example, (reviewer, day), error: false, values);

    [Given(@"^l'exemple d'erreur « (\S+) » de refunds\.create, relu par (\S+) le " + Day + " et livré, que Microcks a importé avec (.+)$")]
    public void AnErrorExampleReviewedAndImported(string example, string reviewer, string day, string values) =>
        AnExampleReviewedAndImported(example, (reviewer, day), error: true, values);

    private void AnExampleReviewedAndImported(string example, (string Reviewer, string Day) review, bool error, string values)
    {
        var line = Line(example);
        Assert.Equal((RefundsCreateKey.Value, review.Reviewer, review.Day, (string?)"merged"), (line.Operation, line.Reviewer, DayOf(line.ReviewedAt), line.State));
        Assert.Equal(error, line.Status?.StartsWith('4') ?? false);
        Import(example, values);
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create, accepté par la règle automatique de \S+, marqué « non relu » et livré, que Microcks a importé avec (.+)$")]
    public void AnExampleOfTheTeamRuleImported(string example, string values)
    {
        var line = Line(example);
        Assert.Equal((RefundsCreateKey.Value, TeamRule, (DateTimeOffset?)null, (string?)"merged"), (line.Operation, line.Reviewer, line.ReviewedAt, line.State));
        Import(example, values);
    }

    [Given(@"^la page de refunds\.create d'(\S+) v(\S+)$")]
    public void ThePageOfRefundsCreate(string name, string apiVersion) => Assert.Equal((api, version), (name, apiVersion));

    [Given(@"^le mock d'(\S+) renvoie (.+) à l'exemple « (\S+) »$")]
    public void TheMockAnswersTheExample(string name, string response, string example)
    {
        Assert.Equal(api, name);
        mocksOfMicrocks.Answer(new Uri(mockAddress), requests.Of(ApiIdentity.Of(api, version), example), AnswerOf(response));
    }

    [Given(@"^le mock d'(\S+) ne répond pas$")]
    public void TheMockDoesNotAnswer(string name)
    {
        Assert.Equal(api, name);
        mocksOfMicrocks.Stop();
    }

    [Given(@"^la page de refunds\.create d'(\S+) v(\S+), où Karim a choisi l'exemple relu « (\S+) »$")]
    public void KarimChoseAReviewedExample(string name, string apiVersion, string example)
    {
        Assert.Equal((api, version), (name, apiVersion));
        Assert.NotEqual(TeamRule, Line(example).Reviewer);
        chosen = example;
    }

    [Given(@"^la page de refunds\.create d'(\S+) v(\S+), où Karim a choisi l'exemple relu « (\S+) », qui pré-remplit l'essai avec (.+)$")]
    public void KarimChoseAReviewedExamplePrefilledWith(string name, string apiVersion, string example, string values)
    {
        KarimChoseAReviewedExample(name, apiVersion, example);
        Assert.Equal(BodyOf(values), requests.Of(ApiIdentity.Of(api, version), example).Body);
    }

    [When(@"^Karim ouvre la liste des exemples proposés pour l'essai de (\S+)$")]
    public async Task KarimOpensTheExamplesOfTheTrialOf(string operation) => await OpenPage(operation);

    [When(@"^Karim ouvre le panneau « Essayer »$")]
    public async Task KarimOpensTheTrialPanel() => await OpenPage(RefundsCreate);

    [When(@"^Karim clique « Essayer »$")]
    public async Task KarimClicksTry()
    {
        await OpenPage(RefundsCreate);
        try
        {
            answer = await new TryExampleOnMockUseCase(sources, sources, microcks, mocksOfMicrocks).HandleAsync(
                new TryExampleOnMockQuery(new ApiName(api), RefundsCreate, chosen), TestContext.Current.CancellationToken);
        }
        catch (MockUnreachableException unreachable)
        {
            refusal = unreachable;
        }
    }

    [Then(@"^« (\S+) » est proposé$")]
    public void TheExampleIsOffered(string example) =>
        Assert.Contains(example, Offered());

    [Then(@"^« (\S+) » n'est pas proposé$")]
    public void TheExampleIsNotOffered(string example)
    {
        Assert.NotNull(page?.Operation?.Trial);
        Assert.DoesNotContain(example, Offered());
    }

    [Then(@"^la cible affichée est l'adresse du mock d'(\S+)$")]
    public void TheTargetShownIsTheMockOf(string name)
    {
        Assert.Equal(api, name);
        Assert.Equal(mockAddress, page?.Operation?.Trial?.Target);
        Assert.Equal(page?.MockAddress, page?.Operation?.Trial?.Target);
    }

    /// <summary>
    /// One target, the mock: the trial carries one address, its target, and the request of each example a path under it; the
    /// trial asks the name of the example only, never an address nor a body written by hand.
    /// </summary>
    [Then(@"^aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main$")]
    public void NoOtherTargetIsOffered()
    {
        var trial = page?.Operation?.Trial;
        Assert.NotNull(trial);
        Assert.Equal(["Examples", "Target"], typeof(OperationTrialViewModel).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(1, Addresses().Count(JsonSerializer.Serialize(trial)));
        Assert.NotEmpty(trial.Examples);
        Assert.All(trial.Examples, example => Assert.False(Uri.IsWellFormedUriString(example.Request.Path, UriKind.Absolute) || example.Request.Path.StartsWith("//", StringComparison.Ordinal)));
        Assert.Equal(["Api", "Example", "Operation"], typeof(TryExampleOnMockQuery).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal));
    }

    [Then(@"^la page indique pour cible l'adresse du mock d'(\S+)$")]
    public void ThePageGivesTheMockAsTarget(string name)
    {
        Assert.Equal(api, name);
        Assert.Equal(mockAddress, page?.Operation?.Trial?.Target);
        Assert.Equal([new Uri(mockAddress)], mocksOfMicrocks.Received.Select(sent => sent.Mock));
    }

    [Then(@"^la page montre la réponse renvoyée par le mock, telle quelle : (.+)$")]
    public void ThePageShowsTheAnswerOfTheMockAsItIs(string response)
    {
        Assert.Null(refusal);
        var sent = AnswerOf(response);
        Assert.Equal((sent.Status, sent.MediaType, sent.Body), (answer?.Status, answer?.MediaType, answer?.Body));
    }

    [Then(@"^la page affiche « (.+) »$")]
    public void ThePageShows(string text)
    {
        Assert.IsType<MockUnreachableException>(refusal);
        Assert.Equal(text, French.Raw("ui.operations.try.unreachable"));
    }

    [Then(@"^aucune réponse n'est affichée$")]
    public void NoAnswerIsShown()
    {
        Assert.Null(answer);
        Assert.Single(mocksOfMicrocks.Received);
    }

    /// <summary>A pass of the projection, then the page of the operation as Karim opens it.</summary>
    private async Task OpenPage(string operation)
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
        page = await new ReadApiOperationUseCase(sources, sources, threshold, microcks, clock).HandleAsync(
            new ReadApiOperationQuery(new ApiName(api), operation), TestContext.Current.CancellationToken);
    }

    private IReadOnlyList<string> Offered() =>
        [.. page?.Operation?.Trial?.Examples.Select(example => example.Example) ?? []];

    /// <summary>Microcks imports the request of this example of refunds.create, a JSON body of the values the step gives.</summary>
    private void Import(string example, string values) =>
        requests.Import(ApiIdentity.Of(api, version), new ImportedExampleRequest(RefundsCreateKey, example, "POST", "/refunds", string.Empty, BodyOf(values))
        {
            Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        });

    /// <summary>The body of a request of refunds.create from its values as a step writes them: « paymentId pay_31Fz9c, amount 4990 (entier en centimes) et currency EUR ».</summary>
    private static string BodyOf(string values)
    {
        var match = RefundValues().Match(values);
        Assert.True(match.Success, "the values of a refund: " + values);
        return new JsonObject
        {
            ["paymentId"] = match.Groups[1].Value,
            ["amount"] = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
            ["currency"] = match.Groups[3].Value,
        }.ToJsonString();
    }

    /// <summary>
    /// The answer of the mock of acme-payments as a step names it: the refund created (« le remboursement rf_1042 au statut
    /// « pending » ») or the error (« l'erreur « unsupported_currency » »), a JSON body with the status the contract of
    /// acme-payments declares for each (tests/Resources/reference/mock-trial: 201 the refund, 422 the error, design of #538).
    /// </summary>
    private static MockAnswer AnswerOf(string response)
    {
        if (Refund().Match(response) is { Success: true } refund)
        {
            return new MockAnswer(201, "application/json",
                new JsonObject { ["id"] = refund.Groups[1].Value, ["status"] = refund.Groups[2].Value }.ToJsonString());
        }

        var error = Error().Match(response);
        Assert.True(error.Success, "an answer of the mock: " + response);
        return new MockAnswer(422, "application/json", new JsonObject { ["error"] = error.Groups[1].Value }.ToJsonString());
    }

    private static Uri MicrocksOf(string address, string name, string apiVersion)
    {
        var path = "/rest/" + name + "/" + apiVersion;
        Assert.EndsWith(path, address, StringComparison.Ordinal);
        return new Uri(address[..^path.Length]);
    }

    private static string DayOf(DateTimeOffset? instant) =>
        instant?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    [GeneratedRegex(@"^paymentId (\S+), amount (\d+) \(entier en centimes\) et currency (\S+)$")]
    private static partial Regex RefundValues();

    [GeneratedRegex(@"^le remboursement (\S+) au statut « (\S+) »$")]
    private static partial Regex Refund();

    [GeneratedRegex(@"^l'erreur « (\S+) »$")]
    private static partial Regex Error();

    /// <summary>The absolute addresses a text holds.</summary>
    [GeneratedRegex(@"[a-z][a-z0-9+.-]*://", RegexOptions.IgnoreCase)]
    private static partial Regex Addresses();

    private JournalLine Line(string example) => Assert.Single(Lines(), line => line.Example == example);

    /// <summary>The openings of the reference journal of the team for this API, each with how its pull request settled.</summary>
    private List<JournalLine> Lines()
    {
        var nodes = File.ReadLines(Path.Combine(shared.FullName, team, Journal)).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        var settled = nodes.Where(node => (string?)node["line"] == "settled")
            .ToDictionary(node => (string)node["address"]!, node => (string?)node["state"]);
        return
        [
            .. nodes.Where(node => (string?)node["line"] == "opened" && (string?)node["api"] == api && (string?)node["version"] == version)
                .Select(node => new JournalLine(
                    (string)node["example"]!, (string)node["operation"]!, (string?)node["status"], (string)node["reviewer"]!,
                    Instant((string?)node["reviewedAt"]), settled.GetValueOrDefault((string)node["address"]!))),
        ];
    }

    private static DateTimeOffset? Instant(string? text) =>
        text is null ? null : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>An opening of the reference journal: its example, operation, status, reviewer and review, and how its pull request settled.</summary>
    private sealed record JournalLine(string Example, string Operation, string? Status, string Reviewer, DateTimeOffset? ReviewedAt, string? State);
}
