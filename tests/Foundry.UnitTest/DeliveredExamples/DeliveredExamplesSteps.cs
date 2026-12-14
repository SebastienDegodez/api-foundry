using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Proposals;
// Bindings of delivered-examples.feature: each pull request enters through the use cases the Review screen calls
// (SubmitProposal, AcceptItem, OpenPullRequest), the team's rule of automatic acceptance wired as the composition root wires
// it; the proposals' retention through ForgetExpiredProposals; the follow-up of the pull requests through
// FollowOpenedPullRequests, as the instance's timer calls it; the team space through ListDeliveredExamples. Proposals,
// decisions and delivered examples are kept in memory, the clocks are moved by the steps, the forge is
// DeliveredExamplesForge. An entry is rendered with the product's French labels (MessageBundle), never a table of these
// bindings. Scenario names start with their number (S1_, S2_).
using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposal;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DeliveredExamples;

[Binding]
public sealed class DeliveredExamplesSteps
{
    private const string Separator = " · ";
    private const string ApiExamples = "kind: APIExamples\n";
    private const string AutomaticAcceptance = "confidenceThreshold: 0.90\nautoAccept: true\n";
    private const string AutomaticallyAcceptedAddress = "https://git.acme.local/paiements/acme-payments/pull/490";
    private const string Opener = "Inès";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly Dictionary<string, MergeReadiness> Closings = new()
    {
        ["fusionnée"] = MergeReadiness.Merged,
        ["fermée sans fusion"] = MergeReadiness.Closed,
        ["encore ouverte"] = MergeReadiness.Ready,
    };

    private readonly MovingTime time = new(Day("2026-12-10"));
    private readonly FixedDecisionClock clock = new();
    private readonly InMemoryProposalStore proposals;
    private readonly InMemoryDecisionJournal decisions = new();
    private readonly InMemoryDeliveredExamplesJournal deliveries = new();
    private readonly DeliveredExamplesForge forge = new();
    private readonly TeamRetentions retentions = new();
    private readonly Dictionary<TeamSpaceId, string> configurations = [];
    private readonly Dictionary<string, ProposalId> proposalOf = [];
    private readonly SubmitProposalUseCase submitProposal;

    private TeamSpaceId team = new("payments-team");
    private RepositoryBranch? @base;
    private ExampleRendering? cited;

    public DeliveredExamplesSteps()
    {
        proposals = new InMemoryProposalStore(time);
        var retrieveAcceptance = new RetrieveAutomaticAcceptanceUseCase(new ConfigurationTexts(configurations));
        var rules = new Rules(teamSpace => Setting(retrieveAcceptance.Handle(new RetrieveAutomaticAcceptanceQuery(teamSpace))));
        var acceptAutomatically = new AcceptAutomaticallyUseCase(proposals, proposals, decisions, clock, Gate(), rules);
        submitProposal = new SubmitProposalUseCase(proposals, acceptAutomatically.HandleAsync, ISubmissionLog.Silent);
    }

    [Given(@"^([a-z-]+) livre les exemples d'([a-z-]+) par PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")]
    public void TheTeamDeliversByPullRequest(string teamSpace, string api, string branch, string repository)
    {
        team = new TeamSpaceId(teamSpace);
        @base = RepositoryBranch.Of(Forge.GitHub, repository, branch);
        Assert.StartsWith(api, @base.Repository.Value.Split('/')[^1], StringComparison.Ordinal);
    }

    [Given(@"^ces PR de ([a-z-]+) se sont ouvertes, chacune pour un exemple accepté dans la revue :$")]
    public async Task ThesePullRequestsOpened(string teamSpace, Table pullRequests)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        foreach (var row in pullRequests.Rows)
        {
            await OpenFromReview(row);
        }
    }

    [When(@"^cette PR de ([a-z-]+) s'ouvre pour une nouvelle version de l'exemple, acceptée dans la revue :$")]
    public async Task ThisPullRequestOpens(string teamSpace, Table pullRequest) => await ThesePullRequestsOpened(teamSpace, pullRequest);

    [Given(@"^la proposition de « ([^»]+) » est oubliée le (\d{4}-\d{2}-\d{2}), après la rétention de (\d+) jours de ([a-z-]+)$")]
    public async Task TheProposalIsForgotten(string example, string date, int days, string teamSpace)
    {
        retentions.Set(new TeamSpaceId(teamSpace), days);
        SetClocks(date);
        await new ForgetExpiredProposalsUseCase(retentions, proposals, time).HandleAsync(new ForgetExpiredProposalsCommand(), TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<ProposalNotFoundException>(() => new RetrieveProposalUseCase(proposals)
            .HandleAsync(new RetrieveProposalQuery(proposalOf[example], team), TestContext.Current.CancellationToken));
    }

    [Given(@"^la règle automatique de ([a-z-]+) a accepté, sans personne, l'exemple « ([^»]+) »$")]
    public async Task TheTeamRuleAccepted(string teamSpace, string example)
    {
        configurations[new TeamSpaceId(teamSpace)] = AutomaticAcceptance;
        SetClocks("2026-12-10");
        await Submit(ProposalOf(Number(AutomaticallyAcceptedAddress)), new ReviewItemDraft(new OperationKey("refunds.create"), example,
            "boundary-values", null, [.. Enumerable.Range(1, 4).Select(index => new ValueDraft("body.v" + index, "\"v" + index + "\"", "contract"))], []));
        Assert.Contains(decisions.Decisions(team), decided => decided.Item.Key.ItemName.Value == example
            && decided.Ruling.Verdict.Decision == VerdictKind.AutomaticallyAccepted);
    }

    [When(@"^la PR qui livre « ([^»]+) » s'ouvre$")]
    public async Task ThePullRequestOpens(string example)
    {
        Assert.False(string.IsNullOrEmpty(example));
        await Open(new Uri(AutomaticallyAcceptedAddress));
    }

    [Given(@"^la forge dit la PR (\d+) (fusionnée|fermée sans fusion|encore ouverte)$")]
    public void TheForgeSays(string number, string closing) => forge.Says(number, Closings[closing]);

    [Given(@"^Foundry a relevé l'état des PR encore ouvertes le (\d{4}-\d{2}-\d{2})$")]
    [When(@"^Foundry relève l'état des PR encore ouvertes le (\d{4}-\d{2}-\d{2})$")]
    public async Task FoundryFollowsThePullRequests(string date)
    {
        SetClocks(date);
        await new FollowOpenedPullRequestsUseCase(deliveries, forge, clock).HandleAsync(new FollowOpenedPullRequestsCommand(), TestContext.Current.CancellationToken);
    }

    [When(@"^Inès ouvre l'espace de ([a-z-]+) le (\d{4}-\d{2}-\d{2})$")]
    public void InesOpensTheTeamSpaceOn(string teamSpace, string date)
    {
        SetClocks(date);
        InesOpensTheTeamSpace(teamSpace);
    }

    [When(@"^Inès ouvre l'espace de ([a-z-]+)$")]
    public void InesOpensTheTeamSpace(string teamSpace) => Assert.Equal(team, new TeamSpaceId(teamSpace));

    [Then(@"^l'espace de ([a-z-]+) affiche (l'entrée|une nouvelle entrée|toujours l'entrée) « ([^»]+) »$")]
    public async Task TheTeamSpaceShows(string teamSpace, string which, string entry)
    {
        var shown = await Space(teamSpace);
        var matching = shown.Where(rendered => rendered.Carries(entry)).ToList();
        Assert.True(matching.Count > 0, "no entry carries « " + entry + " » among " + string.Join(" | ", shown));
        if (which == "une nouvelle entrée")
        {
            Assert.Contains(matching, rendered => shown.Count(other => other.Example == rendered.Example) > 1);
        }
    }

    [Then(@"^l'entrée de « ([^»]+) » (?:affiche|porte) « (.+) »$")]
    public async Task TheEntryOfCarries(string example, string parts)
    {
        cited = await EntryOf(example);
        Assert.True(cited.Carries(parts), "« " + cited + " » does not carry « " + parts + " »");
    }

    [Then(@"^cette entrée porte la mention « livré »$")]
    public void ThisEntryIsDelivered() => Assert.True(cited!.Delivered, cited + " is not delivered");

    [Then(@"^cette entrée ne porte pas la mention « livré »$")]
    public void ThisEntryIsNotDelivered() => Assert.False(cited!.Delivered, cited + " is delivered");

    [Then(@"^l'espace de ([a-z-]+) affiche l'entrée de « ([^»]+) » avec « non relu » à la place d'un relecteur$")]
    public async Task TheEntryIsNotReviewed(string teamSpace, string example)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        var entry = await EntryOf(example);
        Assert.True(entry.Carries(French.Required("ui.deliveredExamples.notReviewed")), entry + " is reviewed");
        Assert.DoesNotContain(entry.Parts, part => part.StartsWith(French.Required("ui.deliveredExamples.reviewedBy", ""), StringComparison.Ordinal));
    }

    [Then(@"^l'espace de ([a-z-]+) n'affiche ni « ([^»]+) » ni « ([^»]+) »$")]
    public async Task TheTeamSpaceShowsNeither(string teamSpace, string first, string second)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        var read = await new ListDeliveredExamplesUseCase(deliveries, new InMemoryMicrocksReadings(), TimeSpan.FromDays(7), time).HandleAsync(new ListDeliveredExamplesQuery(team), TestContext.Current.CancellationToken);
        Assert.NotEmpty(read.Entries);
        string text = read.ToString() + string.Join("\n", await Space(teamSpace));
        Assert.DoesNotContain(first, text, StringComparison.Ordinal);
        Assert.DoesNotContain(second, text, StringComparison.Ordinal);
    }

    private async Task OpenFromReview(DataTableRow row)
    {
        var address = new Uri(Required(row, "adresse de la PR"));
        var example = Required(row, "exemple");
        var reviewer = new Reviewer(Required(row, "accepté par"));
        SetClocks(Cell(row, "ouverte le", "2026-12-10"));
        var proposal = ProposalOf(Number(address.OriginalString));
        var operation = new OperationKey(Cell(row, "opération", "refunds.create"));
        await Submit(proposal, new ReviewItemDraft(operation, example, TechniqueOf(Cell(row, "technique", "")), null,
            [.. TrafficValues(Cell(row, "valeurs du trafic de recette", ""))], []), Cell(row, "API", "acme-payments"), Cell(row, "version", "2.3.0"));
        await new AcceptItemUseCase(proposals, proposals, decisions, clock)
            .HandleAsync(new AcceptItemCommand(proposal, team, new ReviewItemKey(operation, new ItemName(example)), reviewer), TestContext.Current.CancellationToken);
        await Open(address);
    }

    private async Task Submit(ProposalId proposal, ReviewItemDraft item, string api = "acme-payments", string version = "2.3.0")
    {
        proposalOf[item.ItemName] = proposal;
        await submitProposal.HandleAsync(new SubmitProposalCommand(proposal.Value, team, api, version, api + "-" + version,
            [new SubmittedFile("examples/" + api + "-" + version + ".examples.yaml", ApiExamples)], [item]), TestContext.Current.CancellationToken);
    }

    private async Task Open(Uri address)
    {
        forge.Next(address);
        await TraceDoubles.OpenPullRequest(proposals, proposals, Gate(), forge, AdminBindings.DeclaredAndBound(new Declared(@base!.Repository)),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())), (_, _) => Task.CompletedTask,
                TraceDoubles.Journals(decisions, deliveries, clock))
            .HandleAsync(new OpenPullRequestCommand(ProposalOf(Number(address.OriginalString)), team, @base, new Reviewer(Opener)), TestContext.Current.CancellationToken);
    }

    private async Task<List<ExampleRendering>> Space(string teamSpace)
    {
        Assert.Equal(team, new TeamSpaceId(teamSpace));
        return [.. (await new ListDeliveredExamplesUseCase(deliveries, new InMemoryMicrocksReadings(), TimeSpan.FromDays(7), time).HandleAsync(new ListDeliveredExamplesQuery(team), TestContext.Current.CancellationToken)).Entries.Select(Rendered)];
    }

    private async Task<ExampleRendering> EntryOf(string example) =>
        Assert.Single(await Space(team.Value), rendered => rendered.Example == example);

    private static ExampleRendering Rendered(DeliveredExampleEntry entry) => new(entry.Example,
        [
            entry.Api, entry.Version, entry.Operation, entry.Example,
            French.Required("ui.deliveredExamples.technique." + entry.Technique),
            French.Required("ui.deliveredExamples.provenance", entry.Origins.Count == 0
                ? "—"
                : string.Join(", ", entry.Origins.Select(origin => French.Required("ui.deliveredExamples.origin." + origin)))),
            entry.ReviewedBy is { } person
                ? French.Required("ui.deliveredExamples.reviewedBy", person)
                : French.Required("ui.deliveredExamples.notReviewed"),
            entry.OpenedAt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            French.Required("ui.deliveredExamples.pullRequest", entry.PullRequest.Number),
            French.Required("ui.deliveredExamples.state." + entry.State),
        ], entry.Delivered);

    /// <summary>The technique code whose label, in the zone, is this text; <c>boundary-values</c> when the cell is blank.</summary>
    private static string TechniqueOf(string label)
    {
        const string Prefix = "ui.deliveredExamples.technique.";
        if (label.Length == 0)
        {
            return "boundary-values";
        }

        return French.Keys.Where(key => key.StartsWith(Prefix, StringComparison.Ordinal) && French.Required(key) == label)
            .Select(key => key[Prefix.Length..]).Single();
    }

    /// <summary>« amount 2500 centimes, identifiant pay_31Fz9c »: one traffic value per pair, its field and its value.</summary>
    private static IEnumerable<ValueDraft> TrafficValues(string cell) =>
        cell.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split(' '))
            .Select(words => new ValueDraft("request.body." + words[0], JsonText(words[1]), "traffic"));

    private static string JsonText(string value) =>
        value.All(char.IsAsciiDigit) ? value : "\"" + value + "\"";

    private void SetClocks(string date)
    {
        time.Set(Day(date));
        clock.Set(Day(date));
    }

    private static DateTimeOffset Day(string date) =>
        DateTimeOffset.Parse(date + "T09:00:00Z", CultureInfo.InvariantCulture);

    private static ProposalId ProposalOf(string number) => new("acme-payments-proposal-" + number);

    private static string Number(string address) => address[(address.LastIndexOf('/') + 1)..];

    private static string Required(DataTableRow row, string column) =>
        row[column] is { Length: > 0 } cell ? cell : throw new InvalidOperationException("the column « " + column + " » is never blank");

    private static string Cell(DataTableRow row, string column, string standard) =>
        row[column] is { Length: > 0 } cell ? cell : standard;

    private static IDeliverySources Gate() => DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks());

    private static AcceptanceSetting Setting(AutomaticAcceptanceSetting setting) =>
        new(setting.Allowed, new ReviewThreshold(setting.Threshold.Threshold.Value, setting.Threshold.Valid), setting.MergeAllowed);

    /// <summary>An entry as the team space shows it: its parts, joined by « · », and whether it is delivered.</summary>
    private sealed record ExampleRendering(string Example, IReadOnlyList<string> Parts, bool Delivered)
    {
        /// <summary>Whether the entry carries the parts of this citation, in this order.</summary>
        public bool Carries(string citation)
        {
            var next = 0;
            foreach (var part in citation.Split(Separator))
            {
                next = Parts.Skip(next).ToList().IndexOf(part) is var found and >= 0 ? next + found + 1 : -1;
                if (next < 0)
                {
                    return false;
                }
            }

            return true;
        }

        public override string ToString() => string.Join(Separator, Parts) + (Delivered ? " [livré]" : "");
    }

    private sealed class MovingTime(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset moment) => current = moment;

        public override DateTimeOffset GetUtcNow() => current;
    }

    private sealed class TeamRetentions : ITeamTrafficSettingsGateway
    {
        public ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(SettingsOf(teamSpaceId));

        public ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReceptionOf(teamSpaceId));

        private readonly Dictionary<TeamSpaceId, int> days = [];

        public void Set(TeamSpaceId teamSpace, int retentionDays) => days[teamSpace] = retentionDays;

        public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => days.TryGetValue(teamSpaceId, out var kept)
            ? new TrafficSettings(BodyAttributes.Standard(), RetentionPeriod.OfDays(kept))
            : TrafficSettings.Standard();

        public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;
    }

    private sealed class Rules(Func<TeamSpaceId, AcceptanceSetting> of) : ITeamAcceptanceRules
    {
        public AcceptanceSetting Of(TeamSpaceId teamSpaceId) => of(teamSpaceId);

        public ValueTask<AcceptanceSetting> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(of(teamSpaceId));
    }

    private sealed class Declared(RepositoryName repository) : ITeamRepositoriesGateway
    {
        public ValueTask<AllowedRepositories> RepositoriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Repositories(teamSpaceId));

        public AllowedRepositories Repositories(TeamSpaceId teamSpaceId) => new([repository]);
    }

    private sealed class NoBindings : IInstanceBindings
    {
        public RepositoryOwners Owners() => RepositoryOwners.None();
    }

    private sealed class SilentLog : IPullRequestLog
    {
        public void AutomaticMergeNotTaken(string proposalId, string? failure) =>
            throw new InvalidOperationException("no automatic merge in these scenarios: " + failure);

        public void JournalNotKept(string proposalId, string? failure) =>
            throw new InvalidOperationException("the decision journal of these scenarios keeps everything: " + failure);

        public void DeliveredExamplesNotKept(string proposalId, string? failure) =>
            throw new InvalidOperationException("the delivered examples journal of these scenarios keeps everything: " + failure);

        public void DeliveredExamplesNotPinned(string proposalId) =>
            throw new InvalidOperationException("the forge of these scenarios pins every pull request");
    }

    /// <summary>The <c>config.yaml</c> texts of the team folders, by team space.</summary>
    private sealed class ConfigurationTexts(Dictionary<TeamSpaceId, string> texts) : ITeamFolderFilesGateway
    {
        public ValueTask<string?> DictionaryTextAsync(TeamSpaceId teamSpaceId, DictionaryName dictionary, CancellationToken cancellationToken) =>
            ValueTask.FromResult(DictionaryText(teamSpaceId, dictionary));

        public string? DictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) => null;

        public ValueTask<string?> ConfigurationTextOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationTextOf(teamSpaceId));

        public string? ConfigurationTextOf(TeamSpaceId teamSpaceId) => texts.GetValueOrDefault(teamSpaceId);

        public ValueTask<bool> ConfigurationUnreadableAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ConfigurationUnreadable(teamSpaceId));

        public bool ConfigurationUnreadable(TeamSpaceId teamSpaceId) => false;

        public ValueTask<TeamDictionary> ReadDictionaryAsync(DictionaryName dictionary, string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadDictionary(dictionary, text));

        public TeamDictionary ReadDictionary(DictionaryName dictionary, string text) =>
            throw new NotSupportedException("no dictionary is read to accept automatically");

        public ValueTask<string?> MemoryTextAsync(TeamSpaceId teamSpaceId, DictionaryName file, CancellationToken cancellationToken) =>
            ValueTask.FromResult(MemoryText(teamSpaceId, file));

        public string? MemoryText(TeamSpaceId teamSpaceId, DictionaryName file) => null;

        public ValueTask<ConfiguredSettings> ReadConfigurationAsync(string text, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ReadConfiguration(text));

        public ConfiguredSettings ReadConfiguration(string text) => ConfiguredSettings.Unread();
    }
}
