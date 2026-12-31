// Bindings of delivered-examples-in-microcks.feature: the journal of payments-team is written as OpenPullRequest and
// FollowOpenedPullRequests write it; each pass of the projector enters through ReadMicrocksExamples, as the projection
// runs it (a Microcks that does not answer is logged there, never thrown); the team space through ListDeliveredExamples.
// The journal, Microcks (InMemoryMicrocks), the kept reading and the clock are in memory. An example is rendered with the
// product's French labels (MessageBundle), never a table of these bindings. Scenario names start with their number.
using Foundry.Application.Design.Published;
using System.Globalization;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Reqnroll;

namespace Foundry.UnitTest.DeliveredExamples;

[Binding]
public sealed class DeliveredExamplesInMicrocksSteps
{
    private const string Labels = "ui.deliveredExamples.microcks.";
    private const string Repository = "paiements/acme-payments";

    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly DateTimeOffset OpenedAt = new(2027, 1, 5, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly InMemoryMicrocks microcks = new();
    private readonly InMemoryMicrocksReadings readings = new();
    private readonly MovingTime time = new(OpenedAt);
    private readonly Dictionary<string, ReviewItemKey> keys = [];

    private TimeSpan staleAfter = TimeSpan.FromDays(7);
    private DeliveredExamplesViewModel? shown;

    [Given(@"^le journal des exemples livrés de ([a-z-]+) porte ces exemples :$")]
    public void TheJournalHolds(string teamSpace, Table examples)
    {
        Assert.Equal(Team, new TeamSpaceId(teamSpace));
        foreach (var row in examples.Rows)
        {
            var key = new ReviewItemKey(new OperationKey(row["opération"]), new ItemName(row["exemple"]));
            keys[row["exemple"]] = key;
            var address = new Uri("https://git.acme.local/" + Repository + "/pull/" + row["PR"]);
            journal.Record(Team, new ExamplePullRequestOpened(
                new DeliveredExample(new ExampleSubject(ApiIdentity.Of(row["API"], row["version"]), key),
                    new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer(row["relu par"]))),
                new PullRequestOpening(
                    new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, Repository, "main"), new BranchName("foundry/" + row["PR"])),
                        address, new PullRequestPin(row["PR"], new MergeCommit("c0ffee" + row["PR"]))),
                    OpenedAt)));
            if (row["état de la PR"] == "fusionnée")
            {
                journal.Settle(Team, new PullRequestSettled(new PullRequestAddress(address.OriginalString),
                    new PullRequestSettlement(Foundry.Domain.Proposal.PullRequestState.Merged, OpenedAt.AddHours(1))));
            }
        }
    }

    [Given(@"^le seuil d'ancienneté de l'instance est de (\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => staleAfter = TimeSpan.FromDays(days);

    [Given(@"^Microcks a importé pour ([a-z-]+) ([0-9.]+) sur ([a-z.]+) (.+)$")]
    public void MicrocksImported(string api, string version, string operation, string examples) =>
        microcks.Import(ApiIdentity.Of(api, version), Quoted(examples).Select(example => new ReviewItemKey(new OperationKey(operation), new ItemName(example))));

    [Given(@"^Microcks a rejoué « ([^»]+) » (avec succès|en échec) le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void MicrocksReplayed(string example, string outcome, string date, string hour) =>
        microcks.Replay(ApiIdentity.Of("acme-payments", "2.3.0"), keys[example], TestOutcomes.Of(outcome == "avec succès"), At(date, hour));

    [Given(@"^Microcks est arrêté depuis le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void MicrocksIsStopped(string date, string hour)
    {
        time.Set(At(date, hour));
        microcks.Stop();
    }

    [Given(@"^la passe du projecteur a (?:lu|tenté de lire) Microcks le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task TheProjectorReadMicrocks(string date, string hour)
    {
        time.Set(At(date, hour));
        try
        {
            await new ReadMicrocksExamplesUseCase(journal, microcks, new NoHiddenApis(), readings, time).HandleAsync(new ReadMicrocksExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);
        }
        catch (MicrocksUnavailableException)
        {
            // The projection logs a pass that fails and waits for the next one.
        }
    }

    [When(@"^Inès ouvre les exemples livrés de son espace d'équipe le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public async Task InesOpensTheDeliveredExamples(string date, string hour)
    {
        time.Set(At(date, hour));
        shown = await new ListDeliveredExamplesUseCase(journal, readings, staleAfter, time, Contributor.OfTheTeam).HandleAsync(new ListDeliveredExamplesQuery(Team), TestContext.Current.CancellationToken);
    }

    [Then(@"^« ([^»]+) » porte « (.+) »$")]
    public void TheExampleCarries(string example, string text)
    {
        var parts = Rendered(EntryOf(example));
        Assert.True(parts.Contains(text), "« " + example + " » carries « " + string.Join(" · ", parts) + " », not « " + text + " »");
    }

    [Then(@"^« ([^»]+) » ne porte pas « (.+) »$")]
    public void TheExampleDoesNotCarry(string example, string text) =>
        Assert.DoesNotContain(Rendered(EntryOf(example)), part => part.StartsWith(text, StringComparison.Ordinal));

    [Then(@"^aucun résultat de test n'est affiché pour « ([^»]+) »$")]
    public void NoTestIsShownFor(string example)
    {
        var entry = EntryOf(example);
        Assert.NotNull(entry.Microcks);
        Assert.Null(entry.Microcks.LastTest);
        Assert.DoesNotContain(Rendered(entry), part => part.StartsWith("dernier test", StringComparison.Ordinal));
    }

    [Then(@"^les exemples livrés portent la date de la dernière lecture de Microcks, (\d{4}-\d{2}-\d{2})$")]
    public void TheDeliveredExamplesCarryTheReadingDate(string date)
    {
        Assert.NotNull(shown!.MicrocksReadAt);
        Assert.Equal(French.Required(Labels + "readAt", date), French.Required(Labels + "readAt", Day(shown.MicrocksReadAt.Value)));
    }

    [Then(@"^l'état lu dans Microcks porte la mention « ([^»]+) »$")]
    public void TheReadingIsMarked(string mention)
    {
        Assert.True(shown!.Stale, "the reading of " + shown.MicrocksReadAt + " is not stale");
        Assert.Equal(mention, French.Required(Labels + "stale"));
    }

    [Then(@"^les exemples livrés ne montrent pas « ([^»]+) »$")]
    public void TheDeliveredExamplesDoNotShow(string example)
    {
        Assert.NotEmpty(shown!.Entries);
        Assert.All(shown.Entries, entry => Assert.NotNull(entry.Microcks));
        Assert.DoesNotContain(shown.Entries, entry => entry.Example == example);
    }

    private DeliveredExampleEntry EntryOf(string example) => Assert.Single(shown!.Entries, entry => entry.Example == example);

    /// <summary>What Microcks held of an entry, as the team space shows it, with the product's French labels.</summary>
    private static List<string> Rendered(DeliveredExampleEntry entry) => entry.Microcks switch
    {
        null => [],
        { Import: "not-imported" } => [French.Required(Labels + "notImported")],
        { Import: "not-yet-in-later-version", LaterVersion: { } later } => [French.Required(Labels + "laterVersion", entry.Version, later)],
        { Import: "imported", LastTest: null } => [French.Required(Labels + "neverTested")],
        { Import: "imported", LastTest: { } test } =>
            [French.Required(Labels + "imported"), French.Required(Labels + test.Outcome, Day(test.At), test.At.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture))],
        { Import: var import } => throw new InvalidOperationException("no label for « " + import + " »"),
    };

    private static List<string> Quoted(string examples) =>
        [.. examples.Split('«', StringSplitOptions.RemoveEmptyEntries).Select(part => part.Split('»')[0].Trim()).Where(part => part.Length > 0)];

    private static string Day(DateTimeOffset instant) => instant.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string date, string hour) =>
        DateTimeOffset.Parse(date + "T" + hour + ":00Z", CultureInfo.InvariantCulture);

    private sealed class MovingTime(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset current = now;

        public void Set(DateTimeOffset moment) => current = moment;

        public override DateTimeOffset GetUtcNow() => current;
    }
}
