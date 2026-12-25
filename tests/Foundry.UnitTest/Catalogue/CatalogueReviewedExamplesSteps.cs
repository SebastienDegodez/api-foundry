using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of catalogue-reviewed-examples.feature: the examples reviewed and delivered of an operation and their count
// by API, at the use-case level (EP-001-S07, FR-102, FR-104, NFR-02). A pass of the projection
// (ProjectCatalogueUseCase, then ProjectApiExamplesUseCase and ProjectApiOperationsUseCase) lists each API, keeps on
// its entry the examples Proposal and decision delivered by a merged pull request (MergedExampleList, the published
// query IMergedExamples, through the port of the catalogue and its adapter ProposalMergedExamples) and the operations
// its contract describes; Claire reads the catalogue (ReadCatalogueUseCase) and the page of an operation
// (ReadApiOperationUseCase). By the test placement rules of the repository (AGENTS.md: Foundry.UnitTest runs no
// container), Microcks, the bindings of the instance and the stores of the catalogue are the in-memory doubles of
// CatalogueSources; the delivered examples journal is the file journal of payments-team, a copy of the reference
// journal of tests/Resources/reference/reviewed-examples, which the Given steps read back to check it holds what they
// state. The page writes each count and each reviewer in French from the facts Foundry gives, with the messages it
// serves (ui.catalogue.examples.*, ui.operations.examples.*): the steps compose the same texts from the same messages.
// The clocks are fixed; the days are read in UTC.
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Nodes;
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
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-reviewed-examples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueReviewedExamplesSteps : IDisposable
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string TeamRule = "team rule";
    private const string Journal = "delivered-examples.jsonl";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");
    private static readonly string Reference = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "reviewed-examples");

    /// <summary>The techniques as the steps name them in French, by their code.</summary>
    private static readonly Dictionary<string, string> Techniques = new()
    {
        ["nominal"] = "nominal",
        ["erreur déclarée"] = "declared-error",
    };

    /// <summary>The kinds of origin of the values as the steps name them in French, by their code.</summary>
    private static readonly Dictionary<string, string> Origins = new()
    {
        ["dictionnaire"] = "dictionary",
        ["technique"] = "technique",
        ["tirées du dictionnaire"] = "dictionary",
        ["fixées par la technique"] = "technique",
    };

    /// <summary>The messages the page writes its examples with, in French.</summary>
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-reviewed-examples-");
    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private readonly ReadCatalogueUseCase readCatalogue;
    private readonly ReadApiOperationUseCase readOperation;
    private string api = string.Empty;
    private string version = string.Empty;
    private string team = string.Empty;
    private CatalogueViewModel? catalogue;
    private ApiOperationViewModel? page;
    private int reviewedAndDelivered;

    public CatalogueReviewedExamplesSteps()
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
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
        readCatalogue = new ReadCatalogueUseCase(sources, sources, threshold, clock, SignedInUser.MemberOf());
        readOperation = new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf());
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(\S+) v(\S+), de (\S+), importée dans Microcks, dont l'opération refunds\.create$")]
    public void AnApiOfATeamImported(string name, string apiVersion, string owner)
    {
        (api, version, team) = (name, apiVersion, owner);
        var identity = ApiIdentity.Of(name, apiVersion);
        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(identity, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        var contract = $"{name}-{apiVersion}.yaml";
        sources.Hold(identity, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    [Given(@"^le journal des exemples livrés de (\S+), de référence$")]
    public void TheReferenceJournalOf(string owner)
    {
        var folder = Directory.CreateDirectory(Path.Combine(shared.FullName, owner));
        File.Copy(Path.Combine(Reference, owner, Journal), Path.Combine(folder.FullName, Journal));
    }

    [Given(@"^(\d+) exemples d'(\S+) relus par une personne de \S+ et livrés par PR mergée, le dernier livré \(PR mergée\) le " + Day + "$")]
    public void ExamplesReviewedAndDelivered(int count, string name, string day)
    {
        var reviewed = Lines(name).Where(line => line.Reviewer != TeamRule && line.State == "merged").ToList();
        Assert.Equal(count, reviewed.Select(line => line.Example).Distinct().Count());
        Assert.Equal(day, DayOf(reviewed.Max(line => line.SettledAt)));
        reviewedAndDelivered = count;
    }

    [Given(@"^(\d+) exemples d'(\S+) livrés \(PR mergée\) le " + Day + @" après acceptation par la règle automatique de \S+$")]
    public void ExamplesAcceptedByTheTeamRule(int count, string name, string day)
    {
        var automatic = Lines(name).Where(line => line.Reviewer == TeamRule && line.State == "merged").ToList();
        Assert.Equal(count, automatic.Count);
        Assert.All(automatic, line => Assert.Equal(day, DayOf(line.SettledAt)));
    }

    [Given(@"^l'exemple nominal « (\S+) » de refunds\.create, technique « (.+) », valeurs (.+), relu par (.+) le " + Day + "$")]
    public void ANominalExampleReviewed(string example, string technique, string origins, string reviewer, string day) =>
        AnExampleReviewed(example, null, technique, (origins, reviewer, day));

    [Given(@"^l'exemple d'erreur « (\S+) » de refunds\.create, réponse (\d{3}), technique « (.+) », valeurs (.+), relu par (.+) le " + Day + "$")]
    public void AnErrorExampleReviewed(string example, string status, string technique, string origins, string reviewer, string day) =>
        AnExampleReviewed(example, status, technique, (origins, reviewer, day));

    private void AnExampleReviewed(string example, string? status, string technique, (string Origins, string Reviewer, string Day) review)
    {
        var line = Line(example);
        Assert.Equal((Techniques[technique], Origins[review.Origins], review.Reviewer, review.Day, "merged"),
            (line.Technique, string.Join(", ", line.Origins), line.Reviewer, DayOf(line.ReviewedAt), line.State));
        Assert.Equal(status ?? line.Status, line.Status);
    }

    [Given(@"^l'exemple « (\S+) » de refunds\.create livré après acceptation par la règle automatique de \S+$")]
    public void AnExampleOfTheTeamRule(string example) =>
        Assert.Equal((TeamRule, "merged"), (Line(example).Reviewer, Line(example).State));

    [Given(@"^aucun de ces exemples n'a encore été rejoué contre le mock$")]
    public void NoExampleReplayed() =>
        Assert.Equal([Journal], Directory.EnumerateFiles(Path.Combine(shared.FullName, team)).Select(Path.GetFileName));

    [Given(@"^l'exemple « (\S+) » de refunds\.create relu par (.+) dans une PR encore ouverte$")]
    public void AnExampleOfAnOpenPullRequest(string example, string reviewer) =>
        Assert.Equal((reviewer, (string?)null), (Line(example).Reviewer, Line(example).State));

    [Given(@"^l'exemple « (\S+) » de refunds\.create relu par (.+) dans une PR fermée sans fusion$")]
    public void AnExampleOfAClosedPullRequest(string example, string reviewer) =>
        Assert.Equal((reviewer, (string?)"closed"), (Line(example).Reviewer, Line(example).State));

    [When(@"^Claire ouvre le catalogue$")]
    public async Task ClaireOpensTheCatalogue()
    {
        await OpenCatalogue();
    }

    [When(@"^Claire ouvre la page de (\S+)$")]
    public async Task ClaireOpensThePageOf(string operation)
    {
        await OpenPage(operation);
    }

    [When(@"^Claire consulte la carte d'\S+ et la page de (\S+)$")]
    [When(@"^Claire ouvre le catalogue puis la page de (\S+)$")]
    public async Task ClaireOpensTheCatalogueThenThePageOf(string operation)
    {
        await OpenCatalogue();
        await OpenPage(operation);
    }

    [Then(@"^la carte d'(\S+) affiche (?:toujours )?« (.+) »$")]
    public void TheCardShows(string name, string text) => Assert.Equal(text, CountText(Card(name).Examples.Reviewed));

    [Then(@"^le compte porte « (au " + Day + ") »$")]
    public void TheCountIsDated(string dated, string day)
    {
        var examples = Card(api).Examples;
        Assert.Equal(day, DayOf(examples.DeliveredAt));
        Assert.EndsWith(" " + dated, French.Text("ui.catalogue.examples.dated", CountText(examples.Reviewed), DayOf(examples.DeliveredAt)), StringComparison.Ordinal);
    }

    [Then(@"^les (\d+) exemples acceptés par la règle automatique n'entrent pas dans ce compte$")]
    public void TheExamplesOfTheTeamRuleAreNotCounted(int automatic)
    {
        var examples = Card(api).Examples;
        var reviewed = Lines(api).Where(line => line.Reviewer != TeamRule && line.State == "merged").ToList();
        Assert.Equal(reviewed.Select(line => line.Example).Distinct().Count(), examples.Reviewed);
        Assert.Equal(reviewed.Count + automatic, Lines(api).Count(line => line.State == "merged"));
        Assert.Equal(DayOf(reviewed.Max(line => line.SettledAt)), DayOf(examples.DeliveredAt));
    }

    [Then(@"^« (\S+) » est affiché comme nominal, technique « (.+) », provenance « (.+) », « (relu par .+) »$")]
    public void TheNominalExampleIsShownReviewed(string example, string technique, string origins, string reviewedBy) =>
        TheExampleIsShownReviewed(example, ("nominal", null), technique, (origins, reviewedBy));

    [Then(@"^« (\S+) » est affiché comme erreur (\d{3}), technique « (.+) », provenance « (.+) », « (relu par .+) »$")]
    public void TheErrorExampleIsShownReviewed(string example, string status, string technique, string origins, string reviewedBy) =>
        TheExampleIsShownReviewed(example, ("error", status), technique, (origins, reviewedBy));

    private void TheExampleIsShownReviewed(string example, (string Kind, string? Status) answer, string technique, (string Origins, string ReviewedBy) review)
    {
        var shown = Assert.Single(Examples().Reviewed, reviewed => reviewed.Example == example);
        Assert.Equal((answer.Kind, answer.Status ?? shown.Status, Techniques[technique]), (shown.Kind, shown.Status, shown.Technique));
        Assert.Equal([Origins[review.Origins]], shown.Origins);
        Assert.Equal(review.ReviewedBy, French.Text("ui.operations.examples.reviewedBy", shown.ReviewedBy ?? string.Empty, DayOf(shown.ReviewedAt)));
    }

    [Then(@"^« (\S+) » est affiché à part, « (.+) », sans relecteur$")]
    public void TheExampleIsShownApart(string example, string label)
    {
        var shown = Assert.Single(Examples().Automatic, automatic => automatic.Example == example);
        Assert.Null(shown.ReviewedBy);
        Assert.Null(shown.ReviewedAt);
        Assert.DoesNotContain(Examples().Reviewed, reviewed => reviewed.Example == example);
        Assert.Equal(label, French.Text("ui.operations.examples.automatic"));
    }

    [Then(@"^le libellé affiché est « (.+) »$")]
    public void TheLabelShownIs(string label)
    {
        Assert.Equal(label, French.Text("ui.operations.examples.reviewed"));
        Assert.Equal(reviewedAndDelivered, Card(api).Examples.Reviewed);
        Assert.NotEmpty(Examples().Reviewed);
        Assert.All(Examples().Reviewed, reviewed => Assert.NotNull(reviewed.ReviewedBy));
    }

    [Then(@"^le mot « (.+) » n'apparaît pour aucun de ces exemples$")]
    public void TheWordNeverShows(string word)
    {
        // None of these examples was replayed: the card counts none verified, and none is verified on the page (EP-001-S13).
        var card = Card(api).Examples;
        Assert.Equal((0, (DateTimeOffset?)null), (card.Verified, card.VerifiedAt));
        Assert.DoesNotContain(word, CountText(card.Reviewed), StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(Examples().Reviewed);
        Assert.False(Examples().AllVerified);
        Assert.All(Examples().Reviewed.Concat(Examples().Automatic), example => Assert.False(example.Verified));
        Assert.All(Examples().Reviewed.Concat(Examples().Automatic), example => Assert.Null(example.LastTest));
        Assert.DoesNotContain(word, French.Text("ui.operations.examples.reviewed"), StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"^ni « (\S+) » ni « (\S+) » n'apparaissent sur la page de \S+$")]
    public void NeitherShows(string first, string second)
    {
        var shown = Examples().Reviewed.Concat(Examples().Automatic).Select(example => example.Example).ToList();
        Assert.NotEmpty(shown);
        Assert.DoesNotContain(first, shown);
        Assert.DoesNotContain(second, shown);
    }

    /// <summary>A pass of the projection: the catalogue, the examples delivered of each API, the operations of each API.</summary>
    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private async Task OpenCatalogue()
    {
        await Pass();
        catalogue = (await readCatalogue.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken));
    }

    private async Task OpenPage(string operation)
    {
        await Pass();
        page = (await readOperation.HandleAsync(new ReadApiOperationQuery(new ApiName(api), operation), TestContext.Current.CancellationToken));
    }

    private CatalogueApiViewModel Card(string name) =>
        Assert.Single(catalogue!.Apis, card => card.Api.Name.Value == name);

    private OperationExamplesViewModel Examples() => page!.Operation!.Examples;

    /// <summary>The count as the card writes it: zero, one or many (« 12 exemples relus et livrés »).</summary>
    private static string CountText(int count) =>
        French.Text("ui.catalogue.examples." + (count switch { 0 => "zero", 1 => "one", _ => "many" }), count);

    private static string DayOf(DateTimeOffset? instant) =>
        instant?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    private JournalLine Line(string example) => Assert.Single(Lines(api), line => line.Example == example);

    /// <summary>The openings of the reference journal of the team for this API, each with how its pull request settled.</summary>
    private List<JournalLine> Lines(string name)
    {
        var nodes = File.ReadLines(Path.Combine(shared.FullName, team, Journal)).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        var settled = nodes.Where(node => (string?)node["line"] == "settled")
            .ToDictionary(node => (string)node["address"]!, node => ((string?)node["state"], (string?)node["settledAt"]));
        return
        [
            .. nodes.Where(node => (string?)node["line"] == "opened" && (string?)node["api"] == name && (string?)node["version"] == version)
                .Select(node =>
                {
                    var settlement = settled.GetValueOrDefault((string)node["address"]!);
                    return new JournalLine(
                        (string)node["example"]!, (string)node["technique"]!, (string?)node["status"],
                        [.. node["origins"]!.AsArray().Select(origin => (string)origin!)], (string)node["reviewer"]!,
                        Instant((string?)node["reviewedAt"]), settlement.Item1, Instant(settlement.Item2));
                }),
        ];
    }

    private static DateTimeOffset? Instant(string? text) =>
        text is null ? null : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>An opening of the reference journal: its example, technique, status, origins, reviewer and review, and its pull request.</summary>
    private sealed record JournalLine(
        string Example,
        string Technique,
        string? Status,
        IReadOnlyList<string> Origins,
        string Reviewer,
        DateTimeOffset? ReviewedAt,
        string? State,
        DateTimeOffset? SettledAt);
}
