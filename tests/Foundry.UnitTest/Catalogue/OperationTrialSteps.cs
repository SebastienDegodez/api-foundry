using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

// Bindings of operation-trial.feature: Karim tries an operation on the mock of its API from its page, pre-filled by a
// reviewed example (EP-001-S08, FR-104, FR-105), at the use-case level. A pass of the projection (ProjectCatalogueUseCase,
// ProjectApiExamplesUseCase, then ProjectApiOperationsUseCase, which keeps the request of each reviewed example Microcks
// imported, read through IExampleRequestsGateway) lists acme-payments; Karim reads the page of refunds.create
// (ReadApiOperationUseCase), its trial and the examples it offers, then tries one (TryExampleOnMockUseCase), which the
// Foundry server relays to the mock of the API (IMicrocksMocksGateway). By the test placement rules of the repository
// (AGENTS.md: Foundry.UnitTest runs no container), Microcks, its imported requests and its mocks are the in-memory doubles
// CatalogueSources, ImportedExampleRequests and MocksOfMicrocks, the requests and answers read from the test contract of
// tests/Resources/reference/mock-trial (the one the walking skeleton imports into the real Microcks); the delivered
// examples journal is the file journal of payments-team, a copy of the reference journal of that folder, which the Given
// steps read back to check it holds what they state. The clock is fixed; the days are read in UTC.
namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "operation-trial")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OperationTrialSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string TeamRule = "team rule";
    private const string Journal = "delivered-examples.jsonl";
    private const string Operation = "refunds.create";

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
    private ApiIdentity api = ApiIdentity.Of("none", "0.0.0");
    private string team = string.Empty;
    private string mockAddress = string.Empty;
    private Uri microcks = new("https://microcks.invalid");
    private string chosen = string.Empty;
    private ApiOperationViewModel? page;
    private MockAnswerViewModel? answer;
    private MockUnreachableException? refusal;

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
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions())),
            sources, sources, requests);
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks, dont le mock est à l'adresse « (\S+) »$")]
    public void AnApiOfATeamImportedMockedAt(string name, string version, string owner, string address)
    {
        (api, team, mockAddress) = (ApiIdentity.Of(name, version), owner, address);
        var path = "/rest/" + name + "/" + version;
        Assert.EndsWith(path, address, StringComparison.Ordinal);
        microcks = new Uri(address[..^path.Length]);
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        sources.Hold(api, new ContractDocument(MockTrialContract.FileName, MockTrialContract.Text()));
    }

    [Given(@"^le journal des exemples livrés de (\S+), de référence$")]
    public void TheReferenceJournalOf(string owner)
    {
        var folder = Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
        File.Copy(Path.Combine(MockTrialContract.Folder, owner, Journal), Path.Combine(folder.FullName, Journal));
    }

    [Given(@"^refunds\.create d'(\S+) v(\S+) avec « (\S+) » relu par (\S+) le " + Day + "$")]
    public void RefundsCreateWithAReviewedExample(string name, string version, string example, string reviewer, string day)
    {
        Assert.Equal((api.Name.Value, api.Version.Value), (name, version));
        var line = Line(example);
        Assert.Equal(("POST /refunds", reviewer, day, "merged"), (line.Operation, line.Reviewer, DayOf(line.ReviewedAt), line.State));
    }

    [Given(@"^refunds\.create d'(\S+) v(\S+) avec « (\S+) » relu par (\S+) le " + Day + @" et « (\S+) » marqué « non relu »$")]
    public void RefundsCreateWithAReviewedExampleAndOneNotReviewed(string name, string version, string example, string reviewer, string day, string automatic)
    {
        RefundsCreateWithAReviewedExample(name, version, example, reviewer, day);
        var apart = Line(automatic);
        Assert.Equal(("POST /refunds", TeamRule, (DateTimeOffset?)null, "merged"), (apart.Operation, apart.Reviewer, apart.ReviewedAt, apart.State));
    }

    [Given(@"^Microcks a importé la requête de chacun de ces exemples :$")]
    public void MicrocksImportedTheRequestsOf(Table examples)
    {
        foreach (var row in examples.Rows)
        {
            MicrocksImportedTheRequestOf(row["exemple"], row["paymentId"], long.Parse(row["amount (entier en centimes)"], CultureInfo.InvariantCulture), row["currency"]);
        }
    }

    [Given(@"^Microcks a importé la requête de « (\S+) » : paymentId (\S+), amount (\d+) \(entier en centimes\), currency (\S+)$")]
    public void MicrocksImportedTheRequestOf(string example, string paymentId, long amount, string currency)
    {
        var request = MockTrialContract.Request(example);
        var body = JsonNode.Parse(request.Body)!.AsObject();
        Assert.Equal((paymentId, amount, currency), ((string?)body["paymentId"], (long?)body["amount"], (string?)body["currency"]));
        requests.Import(api, request);
    }

    [Given(@"^le mock d'\S+ renvoie pour « (\S+) » (.+)$")]
    public void TheMockAnswers(string example, string told)
    {
        var mocked = MockTrialContract.Answer(example);
        AssertTells(mocked.Body, told);
        mocks.Answer(mockAddress, MockTrialContract.Request(example), mocked);
    }

    [Given(@"^Karim a choisi l'exemple relu « (\S+) », qui pré-remplit l'essai avec amount (\d+) \(entier en centimes\) et currency (\S+)$")]
    public async Task KarimChoseAReviewedExamplePreFilling(string example, long amount, string currency)
    {
        chosen = example;
        await OpenPage();
        var offered = Assert.Single(Trial().Examples, tryable => tryable.Example == example);
        var body = JsonNode.Parse(offered.Request.Body)!.AsObject();
        Assert.Equal((amount, currency), ((long?)body["amount"], (string?)body["currency"]));
    }

    [Given(@"^Karim a choisi l'exemple « (\S+) »$")]
    public void KarimChoseTheExample(string example) => chosen = example;

    [Given(@"^le mock d'\S+ ne répond pas$")]
    public void TheMockDoesNotAnswer() => mocks.Stop();

    [When(@"^Karim ouvre la liste des exemples proposés pour l'essai$")]
    [When(@"^Karim ouvre le panneau « Essayer »$")]
    public async Task KarimOpensTheTrial() => await OpenPage();

    [When(@"^Karim clique « Essayer »$")]
    public async Task KarimClicksTry()
    {
        await OpenPage();
        var trying = new TryExampleOnMockUseCase(sources, sources, microcks, mocks);
        try
        {
            answer = await trying.HandleAsync(new TryExampleOnMockQuery(api.Name, Operation, chosen), TestContext.Current.CancellationToken);
        }
        catch (MockUnreachableException unreachable)
        {
            refusal = unreachable;
        }
    }

    [Then(@"^« (\S+) » est proposé$")]
    public void TheExampleIsOffered(string example) =>
        Assert.Contains(example, Trial().Examples.Select(tryable => tryable.Example));

    [Then(@"^« (\S+) » n'est pas proposé$")]
    public void TheExampleIsNotOffered(string example)
    {
        var offered = Trial().Examples.Select(tryable => tryable.Example).ToList();
        Assert.NotEmpty(offered);
        Assert.DoesNotContain(example, offered);
    }

    [Then(@"^la cible affichée est l'adresse du mock d'\S+$")]
    public void TheTargetShownIsTheMock() => Assert.Equal(mockAddress, Trial().Target);

    [Then(@"^aucune autre cible n'est proposée : ni recette, ni production, ni adresse saisie à la main$")]
    public void NoOtherTarget()
    {
        // The one address the trial holds is the mock's: neither the staging nor the production of the API, nor any other.
        var told = JsonSerializer.Serialize(Trial());
        Assert.Equal([mockAddress], Regex.Matches(told, @"https?://[^""\\]+").Select(found => found.Value.TrimEnd('/')).Distinct());
        // Nothing to enter by hand: trying names the API, the operation and the example, never an address nor a request.
        Assert.Equal(
            ["Api", "Operation", "Example"],
            typeof(TryExampleOnMockQuery).GetConstructors().Single().GetParameters().Select(parameter => parameter.Name));
    }

    [Then(@"^la page indique pour cible l'adresse du mock d'\S+$")]
    public void ThePageTellsTheMockAsTarget()
    {
        Assert.Equal(mockAddress, Trial().Target);
        Assert.Equal([mockAddress], mocks.Calls.Select(call => MocksOfMicrocks.AddressOf(call.Mock)));
    }

    [Then(@"^la page montre la réponse renvoyée par le mock : (.+)$")]
    public void ThePageShowsTheAnswerOfTheMock(string told)
    {
        Assert.Null(refusal);
        Assert.NotNull(answer);
        var mocked = MockTrialContract.Answer(chosen);
        Assert.Equal((mocked.Status, mocked.MediaType, mocked.Body), (answer.Status, answer.MediaType, answer.Body));
        AssertTells(answer.Body, told);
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
        Assert.Single(mocks.Calls);
    }

    /// <summary>The body of an answer of the mock says what the step tells: the refund and its status, or the error.</summary>
    private static void AssertTells(string body, string told)
    {
        var json = JsonNode.Parse(body)!.AsObject();
        if (Regex.Match(told, @"^le remboursement (\S+) au statut « (\S+) »$") is { Success: true } refund)
        {
            Assert.Equal((refund.Groups[1].Value, refund.Groups[2].Value), ((string?)json["id"], (string?)json["status"]));
        }
        else
        {
            var error = Regex.Match(told, @"^l'erreur « (\S+) »$");
            Assert.True(error.Success, "an answer of the mock the steps know: " + told);
            Assert.Equal(error.Groups[1].Value, (string?)json["error"]);
        }
    }

    /// <summary>A pass of the projection: the catalogue, the examples delivered of each API, the operations of each API and the requests of their reviewed examples.</summary>
    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private async Task OpenPage()
    {
        await Pass();
        page = await new ReadApiOperationUseCase(sources, sources, threshold, microcks, clock)
            .HandleAsync(new ReadApiOperationQuery(api.Name, Operation), TestContext.Current.CancellationToken);
    }

    /// <summary>The trial the page of the operation offers.</summary>
    private OperationTrialViewModel Trial()
    {
        Assert.NotNull(page?.Operation);
        Assert.NotNull(page.Operation.Trial);
        return page.Operation.Trial;
    }

    private static string DayOf(DateTimeOffset? instant) =>
        instant?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>The opening of the reference journal of the team for this example of the API, with how its pull request settled.</summary>
    private JournalLine Line(string example)
    {
        var nodes = File.ReadLines(Path.Combine(shared.FullName, team, Journal)).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        var opened = Assert.Single(nodes, node => (string?)node["line"] == "opened" && (string?)node["example"] == example
            && (string?)node["api"] == api.Name.Value && (string?)node["version"] == api.Version.Value);
        var settled = Assert.Single(nodes, node => (string?)node["line"] == "settled" && (string?)node["address"] == (string?)opened["address"]);
        return new JournalLine((string)opened["operation"]!, (string)opened["reviewer"]!, Instant((string?)opened["reviewedAt"]), (string?)settled["state"]);
    }

    private static DateTimeOffset? Instant(string? text) =>
        text is null ? null : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>An opening of the reference journal: its operation, its reviewer and review, and how its pull request settled.</summary>
    private sealed record JournalLine(string Operation, string Reviewer, DateTimeOffset? ReviewedAt, string? State);
}
