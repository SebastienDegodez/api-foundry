// Bindings of catalogue-verified-examples.feature: the examples verified in Microcks, reviewed by a person and replayed with
// success by their last test, on the page of an operation and counted, dated, on the card of each API (EP-001-S13, FR-102,
// FR-104). A pass of the projector runs, in its order, ReadMicrocksExamplesUseCase (the last test of each example of the
// journals, read in Microcks), ProjectCatalogueUseCase, ProjectApiExamplesUseCase (the examples a merged pull request
// delivered, each with its last test, through ProposalMergedExamples and MergedExampleList, which reads the reading kept)
// and ProjectApiOperationsUseCase; Claire reads the catalogue (ReadCatalogueUseCase) and the page of an operation
// (ReadApiOperationUseCase). Every assertion reads what these two queries answer: the page and the card write each label
// in French from the facts Foundry gives, with the messages it serves (ui.catalogue.examples.*, ui.operations.examples.*),
// and the steps compose the same texts from the same messages, never deciding « vérifié » themselves. By the test placement
// rules of the repository (AGENTS.md: Foundry.UnitTest runs no container), the journal, Microcks, the reading kept and the
// stores of the catalogue are in memory; the clock is fixed. Foundry gives each date to the instant and the page writes it
// in the person's time (NFR-03): Claire reads in UTC, as the days and times of the scenarios are written.
using Foundry.UnitTest.ApiAssignments;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-verified-examples")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueVerifiedExamplesSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";
    private const string Passed = "passed";
    private const string Failed = "failed";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    /// <summary>The operations of acme-payments as the page names them, by the key of the review item the journal writes.</summary>
    private static readonly Dictionary<string, string> Keys = new(StringComparer.Ordinal)
    {
        ["refunds.create"] = "POST /refunds",
        ["payments.capture"] = "POST /payments/{paymentId}/capture",
    };

    /// <summary>The techniques as the steps name them in French, by their code.</summary>
    private static readonly Dictionary<string, string> Techniques = new(StringComparer.Ordinal) { ["nominal"] = "nominal" };

    /// <summary>The kinds of origin of the values as the steps name them in French.</summary>
    private static readonly Dictionary<string, OriginKind> Origins = new(StringComparer.Ordinal)
    {
        ["tirées du dictionnaire"] = OriginKind.Dictionary,
    };

    /// <summary>The provenance of the values as the page names it in French, by the code Foundry gives.</summary>
    private static readonly Dictionary<string, string> Provenances = new(StringComparer.Ordinal) { ["dictionnaire"] = "dictionary" };

    /// <summary>The protocols as the card names them in French.</summary>
    private static readonly Dictionary<string, ImportedApiProtocol> Protocols = new(StringComparer.Ordinal)
    {
        ["REST"] = ImportedApiProtocol.Rest,
        ["Événements"] = ImportedApiProtocol.Events,
    };

    /// <summary>The messages the page and the card write their examples with, in French.</summary>
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock clock = new();
    private readonly StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly InMemoryMicrocks microcks = new();
    private readonly InMemoryMicrocksReadings readings = new();
    private readonly ReadMicrocksExamplesUseCase readMicrocks;
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiExamplesUseCase projectExamples;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private readonly ReadCatalogueUseCase readCatalogue;
    private readonly ReadApiOperationUseCase readOperation;
    private readonly Dictionary<string, ExampleSubject> subjects = new(StringComparer.Ordinal);
    private (string Technique, OriginKind Origin, string Reviewer, DateTimeOffset ReviewedAt, DateTimeOffset MergedAt) usual;
    private string api = string.Empty;
    private string version = string.Empty;
    private string team = string.Empty;
    private int pullRequest = 100;
    private int verifiedStated;
    private CatalogueViewModel? catalogue;
    private ApiOperationViewModel? page;

    public CatalogueVerifiedExamplesSteps()
    {
        var shapes = new YamlContractShapes();
        readMicrocks = new ReadMicrocksExamplesUseCase(journal, microcks, readings, clock);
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
        projectExamples = new ProjectApiExamplesUseCase(sources, new ProposalMergedExamples(new MergedExampleList(journal, readings)));
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
        readCatalogue = new ReadCatalogueUseCase(sources, sources, threshold, clock, SignedInUser.MemberOf());
        readOperation = new ReadApiOperationUseCase(sources, sources, new CatalogueFreshness(threshold, clock), new Uri("https://microcks.acme.internal"), SignedInUser.MemberOf());
    }

    [Given(@"^(\S+) v(\S+), de (\S+), dont les opérations refunds\.create et payments\.capture$")]
    public void AnApiOfATeam(string name, string apiVersion, string owner)
    {
        (api, version, team) = (name, apiVersion, owner);
        Imported(name, apiVersion, ImportedApiProtocol.Rest);
        var contract = $"{name}-{apiVersion}.yaml";
        sources.Hold(ApiIdentity.Of(name, apiVersion), new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    [Given(@"^sauf mention contraire, chaque exemple est de technique « (.+) », aux valeurs (.+), relu par (\S+) le " + Day + " et livré par une PR mergée le " + Day + "$")]
    public void TheUsualExample(string technique, string origins, string reviewer, string reviewedOn, string mergedOn) =>
        usual = (Techniques[technique], Origins[origins], reviewer, At(reviewedOn, null), At(mergedOn, null));

    [Given(@"^l'exemple (\S+) de (\S+), relu par (\S+) et livré$")]
    public void AnExampleReviewedBy(string example, string operation, string reviewer) =>
        Delivered(api, version, (Keys[operation], example), new ExampleAcceptance(new Reviewer(reviewer), usual.ReviewedAt));

    [Given(@"^l'exemple (\S+) de (\S+), relu le " + Day + " et livré$")]
    public void AnExampleReviewedOn(string example, string operation, string reviewedOn) =>
        Delivered(api, version, (Keys[operation], example), new ExampleAcceptance(new Reviewer(usual.Reviewer), At(reviewedOn, null)));

    [Given(@"^l'exemple (\S+) de (\S+), accepté par la règle automatique de \S+ sans relecture et livré$")]
    public void AnExampleOfTheTeamRule(string example, string operation) =>
        Delivered(api, version, (Keys[operation], example), ExampleAcceptance.TeamRule);

    [Given(@"^Microcks a rejoué (\S+) avec succès le " + Day + " à " + Time + ", son dernier test$")]
    public void MicrocksReplayedWithSuccessAt(string example, string day, string time) =>
        Replayed(example, TestOutcome.Passed, At(day, time));

    [Given(@"^Microcks a rejoué (\S+) avec succès le " + Day + ", son dernier test$")]
    public void MicrocksReplayedWithSuccessOn(string example, string day) =>
        Replayed(example, TestOutcome.Passed, At(day, null));

    [Given(@"^Microcks a rejoué (\S+) avec succès le " + Day + " puis en échec au dernier test du " + Day + "$")]
    public void MicrocksReplayedWithSuccessThenFailed(string example, string first, string last)
    {
        Replayed(example, TestOutcome.Passed, At(first, null));
        Replayed(example, TestOutcome.Failed, At(last, null));
    }

    [Given(@"^(\S+) a (\d+) exemples relus et livrés dont (\d+) ont réussi leur dernier test Microcks, le plus récent le " + Day + " :$")]
    public void ExamplesReviewedSomeReplayed(string name, int reviewed, int passed, string mostRecent, Table examples)
    {
        Assert.Equal(api, name);
        var lastTests = examples.Rows.Select(row => (Example: row["exemple"], Operation: row["opération"], Test: LastTestOf(row["dernier test Microcks"]))).ToList();
        Assert.Equal(reviewed, lastTests.Count);
        Assert.Equal(passed, lastTests.Count(row => row.Test is not null));
        Assert.Equal(mostRecent, DayOf(lastTests.Max(row => row.Test)));
        foreach (var (example, operation, test) in lastTests)
        {
            Delivered(api, version, (Keys[operation], example), new ExampleAcceptance(new Reviewer(usual.Reviewer), usual.ReviewedAt));
            if (test is { } at)
            {
                Replayed(example, TestOutcome.Passed, at);
            }
        }

        verifiedStated = passed;
    }

    [Given(@"^(\S+) est un exemple relu et livré d'(\S+) qu'aucun test Microcks n'a encore rejoué$")]
    public void AnExampleNeverReplayed(string example, string name)
    {
        // Declarative: the table of the step before delivers the example and replays nothing of it; this step names the
        // subject of the scenario and asks nothing of the journal nor of Microcks.
    }

    [Given(@"^les exemples relus et livrés de (\S+) ont tous réussi leur dernier test Microcks :$")]
    public void EveryReviewedExampleReplayed(string operation, Table examples)
    {
        foreach (var row in examples.Rows)
        {
            Delivered(api, version, (Keys[operation], row["exemple"]), new ExampleAcceptance(new Reviewer(usual.Reviewer), usual.ReviewedAt));
            Replayed(row["exemple"], TestOutcome.Passed, LastTestOf(row["dernier test Microcks"])!.Value);
        }
    }

    [Given(@"^(\S+) v(\S+), API (REST|Événements) de (\S+), a (\d+) exemples relus et livrés, tous au dernier test Microcks réussi, le plus récent le " + Day + "$")]
    public void ExamplesAllReplayed(string name, string apiVersion, string protocol, string owner, int count, string mostRecent)
    {
        if (name != api)
        {
            team = owner;
            Imported(name, apiVersion, Protocols[protocol]);
        }

        Assert.Equal((owner, Protocols[protocol] == ImportedApiProtocol.Rest), (team, name == api));
        foreach (var number in Enumerable.Range(1, count))
        {
            var example = $"{name}-{number:D2}";
            Delivered(name, apiVersion, (Keys["refunds.create"], example), new ExampleAcceptance(new Reviewer(usual.Reviewer), usual.ReviewedAt));
            Replayed(example, TestOutcome.Passed, At(mostRecent, null));
        }

        verifiedStated = count;
    }

    [When(@"^Claire ouvre la page de (\S+)$")]
    public async Task ClaireOpensThePageOf(string operation)
    {
        await Pass();
        catalogue = await readCatalogue.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);
        page = await readOperation.HandleAsync(new ReadApiOperationQuery(new ApiName(api), operation), TestContext.Current.CancellationToken);
    }

    [When(@"^Claire regarde la carte (?:d'|de l'API )(\S+) au catalogue$")]
    public async Task ClaireLooksAtTheCardOf(string name)
    {
        api = name;
        await Pass();
        catalogue = await readCatalogue.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);
    }

    [Then(@"^(\S+) porte « (Rejoué dans Microcks) » avec la date du " + Day + "$")]
    public void TheExampleIsReplayedOn(string example, string replayed, string day)
    {
        var shown = Reviewed(example);
        var told = Replay(shown);
        Assert.True(told is not null, "« " + example + " » is shown « " + Standing(shown, reviewed: true) + " », without « " + replayed + " »");
        Assert.StartsWith(replayed, told, StringComparison.Ordinal);
        Assert.EndsWith(day, told, StringComparison.Ordinal);
        Assert.Equal((Passed, day), (shown.LastTest!.Outcome, DayOf(shown.LastTest.At)));
    }

    [Then(@"^(\S+) porte le libellé « (vérifié) », avec sa technique « (.+) », la provenance « (.+) » et « (relu par .+) »$")]
    public void TheExampleIsVerified(string example, string verified, string technique, string origins, string reviewedBy)
    {
        var shown = Reviewed(example);
        Assert.Equal(verified, Standing(shown, reviewed: true));
        Assert.Equal(Techniques[technique], shown.Technique);
        Assert.Equal([Provenances[origins]], shown.Origins);
        Assert.Equal(reviewedBy, French.Text("ui.operations.examples.reviewedBy", shown.ReviewedBy ?? string.Empty, DayOf(shown.ReviewedAt)));
    }

    [Then(@"^(\S+) porte « (relu et livré) », sans « (Rejoué dans Microcks) » ni libellé « (vérifié) »$")]
    public void TheExampleStaysReviewed(string example, string standing, string replayed, string verified)
    {
        var shown = Reviewed(example);
        Assert.Equal(standing, Standing(shown, reviewed: true));
        Assert.NotEqual(verified, Standing(shown, reviewed: true));
        Assert.DoesNotContain(Parts(shown, reviewed: true), part => part.Contains(replayed, StringComparison.Ordinal));
    }

    [Then(@"^(\S+) porte « (relu et livré · dernier test échoué le " + Day + ") », sans libellé « (vérifié) »$")]
    public void TheExampleLastFailed(string example, string standing, string day, string verified)
    {
        var shown = Reviewed(example);
        Assert.Equal(standing, Standing(shown, reviewed: true));
        Assert.Equal((Failed, day), (shown.LastTest?.Outcome, DayOf(shown.LastTest?.At)));
        Assert.DoesNotContain(verified, Parts(shown, reviewed: true));
    }

    [Then(@"^(\S+) porte « (non relu · rejoué dans Microcks) », sans libellé « (vérifié) »$")]
    public void TheExampleOfTheTeamRuleIsReplayed(string example, string standing, string verified)
    {
        var shown = Assert.Single(Examples().Automatic, automatic => automatic.Example == example);
        Assert.EndsWith(standing, Standing(shown, reviewed: false), StringComparison.Ordinal);
        Assert.DoesNotContain(verified, Parts(shown, reviewed: false));
        Assert.DoesNotContain(Examples().Reviewed, reviewed => reviewed.Example == example);
        Assert.DoesNotContain(verified, Title(Examples()), StringComparison.Ordinal);
    }

    [Then(@"^(\S+) n'entre pas dans le compte d'exemples vérifiés de la carte$")]
    public void TheExampleIsNotCounted(string example)
    {
        var shown = Examples().Reviewed.Concat(Examples().Automatic).Single(item => item.Example == example);
        Assert.False(shown.Verified, "« " + example + " » is verified on the page");
        Assert.Equal(verifiedStated, Card(api).Examples.Verified);
    }

    [Then(@"^la carte des exemples a pour titre « (.+) », avec « (.+) »$")]
    public void TheExamplesAreTitled(string title, string subtitle) =>
        Assert.Equal((title, subtitle), (Title(Examples()), Subtitle(Examples())));

    [Then(@"^(\S+) et (\S+) portent chacun la pastille « (.+) »$")]
    public void BothCarryTheBadge(string first, string second, string badge)
    {
        Assert.Equal(badge, Badge(Reviewed(first)));
        Assert.Equal(badge, Badge(Reviewed(second)));
    }

    [Then(@"^la carte montre « (.+) »$")]
    public void TheCardShows(string text) => Assert.StartsWith(text, CountText(Card(api)), StringComparison.Ordinal);

    [Then(@"^ce compte porte la date du " + Day + "$")]
    public void TheCountIsDated(string day)
    {
        var card = Card(api);
        Assert.Equal(day, DayOf(card.Examples.VerifiedAt));
        Assert.EndsWith(" " + day, French.Text("ui.catalogue.examples.dated", CountText(card), DayOf(card.Examples.VerifiedAt)), StringComparison.Ordinal);
    }

    [Then(@"^la carte de l'API (\S+) montre « (.+) »$")]
    public void TheCardOfShows(string name, string line) => Assert.Equal(line, CountText(Card(name)));

    /// <summary>A pass of the projector, in its order: Microcks read first, then the catalogue, its examples, its operations.</summary>
    private async Task Pass()
    {
        var token = TestContext.Current.CancellationToken;
        await readMicrocks.HandleAsync(new ReadMicrocksExamplesCommand(PassId.New()), token);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
        await projectExamples.HandleAsync(new ProjectApiExamplesCommand(PassId.New()), token);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), token);
    }

    /// <summary>The API imported in Microcks by the repository of its team, bound to that team.</summary>
    private void Imported(string name, string apiVersion, ImportedApiProtocol protocol)
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, apiVersion), [new RepositoryName(Forge.GitHub, team + "/" + name)], []) { Protocol = protocol });
    }

    /// <summary>The example, of the usual technique and values, accepted so, delivered by its own pull request merged on the usual day, and imported by Microcks.</summary>
    private void Delivered(string name, string apiVersion, (string Operation, string Name) example, ExampleAcceptance acceptance)
    {
        var subject = new ExampleSubject(ApiIdentity.Of(name, apiVersion), new ReviewItemKey(new OperationKey(example.Operation), new ItemName(example.Name)));
        subjects[example.Name] = subject;
        var number = (++pullRequest).ToString(CultureInfo.InvariantCulture);
        var repository = team + "/" + name;
        var address = new Uri("https://github.com/" + repository + "/pull/" + number);
        var teamSpace = new TeamSpaceId(team);
        journal.Record(teamSpace, new ExamplePullRequestOpened(
            new DeliveredExample(subject, new ExampleReview(new ExampleProduction(usual.Technique, new ValueOrigins([usual.Origin])), acceptance)),
            new PullRequestOpening(
                new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, repository, "main"), new BranchName("foundry/proposal-" + number)),
                    address, new PullRequestPin(number, new MergeCommit("c0ffee" + number))),
                usual.MergedAt.AddHours(-1))));
        journal.Settle(teamSpace, new PullRequestSettled(new PullRequestAddress(address.OriginalString),
            new PullRequestSettlement(Foundry.Domain.Proposal.PullRequestState.Merged, usual.MergedAt)));
        microcks.Import(subject.Api, [subject.Key]);
    }

    /// <summary>A finished test of Microcks that replayed this example.</summary>
    private void Replayed(string example, TestOutcome outcome, DateTimeOffset at) =>
        microcks.Replay(subjects[example].Api, subjects[example].Key, outcome, at);

    private CatalogueApiViewModel Card(string name) => Assert.Single(catalogue!.Apis, card => card.Api.Name.Value == name);

    private OperationExamplesViewModel Examples() => page!.Operation!.Examples;

    private OperationExampleViewModel Reviewed(string example) => Assert.Single(Examples().Reviewed, reviewed => reviewed.Example == example);

    /// <summary>
    /// The count of the card as it writes it: the verified examples when it counts some (« 48 exemples vérifiés dans
    /// Microcks », « 12 messages exemples vérifiés » for an Events API), else the reviewed ones (« 5 exemples relus et livrés »).
    /// </summary>
    private static string CountText(CatalogueApiViewModel card)
    {
        var examples = card.Examples;
        if (examples.Verified == 0)
        {
            return French.Text("ui.catalogue.examples." + Plural(examples.Reviewed), examples.Reviewed);
        }

        var family = card.Protocol == ApiProtocol.Events.Name ? "ui.catalogue.examples.verifiedMessages." : "ui.catalogue.examples.verified.";
        return French.Text(family + Plural(examples.Verified), examples.Verified);
    }

    private static string Plural(int count) => count switch { 0 => "zero", 1 => "one", _ => "many" };

    /// <summary>The standing of an example as the page writes it, from what Foundry says of it.</summary>
    private static string Standing(OperationExampleViewModel example, bool reviewed) => (reviewed, example.Verified, example.LastTest?.Outcome) switch
    {
        (true, true, _) => French.Text("ui.operations.examples.verified"),
        (true, false, Failed) => French.Text("ui.operations.examples.reviewedLastFailed", DayOf(example.LastTest!.At)),
        (true, false, _) => French.Text("ui.operations.examples.reviewed"),
        (false, _, Passed) => French.Text("ui.operations.examples.automaticReplayed"),
        _ => French.Text("ui.operations.examples.automatic"),
    };

    /// <summary>« Rejoué dans Microcks le … » as the page writes it for a verified example; none otherwise.</summary>
    private static string? Replay(OperationExampleViewModel example) =>
        example is { Verified: true, LastTest: { } test } ? French.Text("ui.operations.examples.replayedOn", DayOf(test.At)) : null;

    /// <summary>The badge « ✓ Rejoué dans Microcks » of a verified example; none otherwise.</summary>
    private static string? Badge(OperationExampleViewModel example) =>
        example.Verified ? French.Text("ui.operations.examples.replayedBadge") : null;

    /// <summary>Every label the page writes for this example: its badge, its replay, its standing.</summary>
    private static IReadOnlyList<string> Parts(OperationExampleViewModel example, bool reviewed) =>
        [.. new[] { Badge(example), Replay(example), Standing(example, reviewed) }.OfType<string>()];

    /// <summary>The title of the examples of the operation as the page writes it.</summary>
    private static string Title(OperationExamplesViewModel examples) =>
        French.Text(examples.AllVerified ? "ui.operations.examples.verifiedTitle" : "ui.operations.examples");

    /// <summary>The line under that title: every reviewed example replayed, some verified out of all, or none.</summary>
    private static string? Subtitle(OperationExamplesViewModel examples)
    {
        var verified = examples.Reviewed.Count(example => example.Verified);
        return examples.AllVerified
            ? French.Text("ui.operations.examples.allReplayed." + Plural(examples.Reviewed.Count), examples.Reviewed.Count)
            : verified > 0 ? French.Text("ui.operations.examples.someVerified", verified, examples.Reviewed.Count) : null;
    }

    /// <summary>The instant of a last test as a row writes it: « réussi le 2026-12-08 à 06:10 », or « aucun ».</summary>
    private static DateTimeOffset? LastTestOf(string text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text, "^réussi le " + Day + " à " + Time + "$");
        return text == "aucun" ? null : At(match.Groups[1].Value, match.Groups[2].Value);
    }

    private static DateTimeOffset At(string day, string? time) => DateTimeOffset.ParseExact(
        day + " " + (string.IsNullOrEmpty(time) ? "00:00" : time), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static string DayOf(DateTimeOffset? instant) =>
        instant?.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
}
