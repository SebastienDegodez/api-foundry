// Bindings of traffic-counts.feature: the Collector's exports are kept in the memory of the replica that receives them
// (ReplicaTraffic), as the OTLP reception keeps them; CountingFoundry runs, on the clock of the scenarios, Test design's
// CountObservedTrafficUseCase every ten minutes and at a clean stop, the projector's SumTrafficCountsUseCase, and the team
// space's ReadTrafficCountsUseCase, the scenarios observing only what the team space reads. A restart keeps the shared
// volume (SharedCountsVolume) and nothing of the replica's memory.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Reqnroll;
using static Foundry.Application.Design.TrafficCountsViewModel;
using ServerCall = Foundry.UnitTest.TrafficCounts.ReplicaTraffic.ServerCall;

namespace Foundry.UnitTest.TrafficCounts;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class TrafficCountsSteps
{
    private const string Refunds = "refunds.create";
    private const string Capture = "payments.capture";
    private const string Reason = "reason";
    private const string Breaking = "breaking";

    /// <summary>What the team space shows of an operation, as the steps name it.</summary>
    private static readonly Dictionary<string, string> TrafficStates = new() { ["pas de trafic observé"] = "no-traffic-observed" };

    /// <summary>An operation nobody called is never reported (E2.10), as the coverage of the contract writes it.</summary>
    private const string NotReported = "not-reported";

    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");

    private readonly CountingFoundry foundry = new();

    private string service = string.Empty;
    private decimal most;
    private DateTimeOffset lastCall;
    private IReadOnlyList<string> carried = [];
    private TrafficCountsViewModel? shown;

    private TrafficCountsViewModel Shown => shown ?? throw new InvalidOperationException("the team space was not opened");

    [Given(@"^acme-payments 2\.3\.0, l'API de payments-team importée depuis son dépôt (acme/payments-contracts), déclare refunds\.create, qui reçoit paymentId, reason, iban et amount, borné à (\d+) centimes, et payments\.capture$")]
    public void AcmePaymentsOfPaymentsTeam(string repository, decimal bound)
    {
        most = bound;
        foundry.ImportApi(
            AcmePayments.Identity,
            AcmePayments.Contract(bound),
            PaymentsTeam,
            new RepositoryName(Forge.GitHub, repository),
            new RepositoryScope(Forge.GitHub, repository.Split('/')[0] + "/*"));
    }

    [Given(@"^le flux « ([^»]+) » de payments-team rattaché à acme-payments 2\.3\.0$")]
    public void TheFlowBoundToAcmePayments(string flow)
    {
        service = flow;
        foundry.BindFlow(AcmePayments.Identity, flow);
    }

    [Given(@"^payments-team garde son trafic (\d+) jours, sa rétention par défaut$")]
    public void PaymentsTeamKeepsItsTraffic(int days) => foundry.Settings.Keep(PaymentsTeam, days);

    [Given(@"^Foundry compte le trafic de recette toutes les (\d+) minutes depuis le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void FoundryCountsSince(int minutes, string day, string time)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), CountingFoundry.Pass);
        foundry.Start(At(day, time));
    }

    [Given(@"^(\d[\d ]*) appels de recette à refunds\.create d'acme-payments sur (\d+) jours, le dernier reçu le (\S+) à (\S+), reason présent dans (\d[\d ]*), (\d+) appels enfreignant une règle classée cassante$")]
    public void RefundsCalls(string total, int days, string day, string time, string withReason, int breaking)
    {
        var calls = Number(total);
        var withoutReason = calls - Number(withReason);
        lastCall = At(day, time);
        var spacing = TimeSpan.FromDays(days) / calls;
        for (var index = 1; index <= calls; index++)
        {
            var amount = index > calls - breaking ? most + 1 : most;
            var reason = index > withoutReason ? ",\"reason\":\"requested_by_customer\"" : string.Empty;
            var body = "{\"paymentId\":\"pay_" + index.ToString(CultureInfo.InvariantCulture) + "\",\"iban\":\"FR14 2004 1010 0505 0001 3M02 606\""
                + reason + ",\"amount\":" + amount.ToString(CultureInfo.InvariantCulture) + "}";
            foundry.Receive(lastCall - (spacing * (calls - index)), PaymentsTeam, service, [Call(Refunds, body, string.Empty)]);
        }
    }

    [Given(@"^Foundry, arrêté proprement le (\S+) à (\S+), moins de (\d+) minutes après ce dernier appel, a redémarré \(même version\)$")]
    public void FoundryStoppedCleanlyThenRestarted(string day, string time, int minutes)
    {
        var stopped = At(day, time);
        Assert.InRange(stopped - lastCall, TimeSpan.Zero, TimeSpan.FromMinutes(minutes));
        foundry.Restart(stopped);
    }

    [Given(@"^un appel de recette à refunds\.create portant paymentId (\S+), amount (\d+) \(centimes\) et l'IBAN (.+)$")]
    public void ARefundCarryingValues(string payment, int amount, string iban)
    {
        var request = "{\"paymentId\":\"" + payment + "\",\"amount\":" + amount.ToString(CultureInfo.InvariantCulture) + ",\"iban\":\"" + iban + "\"}";
        var response = "{\"paymentId\":\"" + payment + "\",\"amount\":" + amount.ToString(CultureInfo.InvariantCulture) + "}";
        carried = [iban, iban.Replace(" ", string.Empty, StringComparison.Ordinal), request, response];
        foundry.Receive(foundry.Clock.Now, PaymentsTeam, service, [Call(Refunds, request, response)]);
    }

    [Given(@"^payments\.capture sans aucun appel de recette sur les (\d+) jours$")]
    public void NoCaptureCall(int days) => foundry.AdvanceTo(foundry.Clock.Now + TimeSpan.FromDays(days));

    [Given(@"^Foundry a redémarré \(même version\) depuis(?: cet appel)?$")]
    public void FoundryRestarted() => foundry.Restart(foundry.Clock.Now);

    [When(@"^Inès ouvre l'espace d'équipe de payments-team le (\S+) à (\S+)$")]
    public void InesOpensTheTeamSpaceAt(string day, string time)
    {
        foundry.AdvanceTo(At(day, time));
        InesOpensTheTeamSpace();
    }

    [When(@"^Inès ouvre l'espace d'équipe de payments-team$")]
    public void InesOpensTheTeamSpace() => shown = foundry.Read(PaymentsTeam);

    [Then(@"^elle voit pour refunds\.create (\d[\d ]*) appels, reason présent dans (\d[\d ]*) appels et (\d+) écart cassant \((\d+) appels\)$")]
    public void SheSeesTheCountsOfRefunds(string calls, string withReason, int breaking, int breakingCalls) =>
        Assert.Equal(((int?)Number(calls), (int?)Number(withReason), (int?)breaking, (int?)breakingCalls), CountsOf(Operation(Refunds)));

    [Then(@"^la fenêtre observée de (\d+) jours, la rétention de payments-team, est indiquée$")]
    public void TheWindowIsShown(long days) => Assert.Equal(days, Shown.WindowDays);

    [Then(@"^elle voit pour refunds\.create (\d[\d ]*) appels, reason dans (\d[\d ]*) appels, (\d+) écart cassant \((\d+) appels\) et la fenêtre observée de (\d+) jours$")]
    public void SheStillSeesTheCountsOfRefunds(string calls, string withReason, int breaking, int breakingCalls, long days)
    {
        var (counted, reason, breakings, breakingCounted) = CountsOf(Operation(Refunds));
        Assert.Equal(
            ((int?)Number(calls), (int?)Number(withReason), (int?)breaking, (int?)breakingCalls, days),
            (counted, reason, breakings, breakingCounted, Shown.WindowDays));
    }

    [Then(@"^ni (\S+), ni (\d+), ni l'IBAN, ni aucun corps de requête ou de réponse n'apparaissent dans l'espace d'équipe$")]
    public void NoValueOfTheTrafficIsShown(string payment, int amount)
    {
        // The call is counted: its absence from an empty team space would prove nothing.
        Assert.Equal(1, Operation(Refunds).Calls);
        var json = JsonSerializer.Serialize(Shown);
        Assert.All(carried.Prepend(payment), value => Assert.DoesNotContain(value, json, StringComparison.Ordinal));
        var leaves = Leaves(JsonDocument.Parse(json).RootElement).ToList();
        Assert.DoesNotContain(leaves, leaf => leaf.Contains(amount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [Then(@"^elle ne voit pour refunds\.create que des noms d'opération, de champ et de règle, la classe cassant / non cassant, la fenêtre observée et des nombres$")]
    public void SheSeesOnlyNamesAndNumbers()
    {
        var refunds = Operation(Refunds);
        var names = AcmePayments.Names();
        var shownTexts = Texts(JsonSerializer.SerializeToElement(Shown)).ToList();
        Assert.Contains(refunds.Operation, shownTexts);
        Assert.All(shownTexts, text => Assert.True(
            names.Contains(text) || Vocabulary().IsMatch(text) || Status().IsMatch(text) || IsInstant(text),
            "the team space shows « " + text + " », which is neither a name, a class, a window nor a number"));
    }

    [Then(@"^elle voit pour payments\.capture « ([^»]+) »$")]
    public void SheSeesTheTrafficOfCapture(string traffic) => Assert.Equal(TrafficStates[traffic], Operation(Capture).Traffic);

    [Then(@"^ni « 0 écart » ni une alerte ne sont affichés pour payments\.capture$")]
    public void NeitherZeroDivergenceNorAlertForCapture()
    {
        var capture = Operation(Capture);
        Assert.Equal(((int?)null, (int?)null, 0, NotReported), (capture.Breaking, capture.NonBreaking, capture.Divergences.Count, capture.Impact));
    }

    /// <summary>The calls, the calls carrying <c>reason</c>, the breaking divergences and the calls of the breaking one.</summary>
    private static (int? Calls, int? WithReason, int? Breaking, int? BreakingCalls) CountsOf(OperationCountsView operation) =>
        (operation.Calls,
            operation.Fields.FirstOrDefault(field => field.Field == Reason)?.Calls,
            operation.Breaking,
            operation.Divergences.Where(divergence => divergence.Impact == Breaking).Select(divergence => (int?)divergence.Calls).SingleOrDefault());

    private OperationCountsView Operation(string name)
    {
        var key = AcmePayments.Operation(name).Value;
        var api = Shown.Apis.FirstOrDefault(listed =>
                listed.ApiName == AcmePayments.Identity.Name.Value && listed.ApiVersion == AcmePayments.Identity.Version.Value)
            ?? throw new Xunit.Sdk.XunitException("acme-payments 2.3.0 is not shown in the team space of payments-team: " + Shown);
        return api.Operations.FirstOrDefault(operation => operation.Operation == key)
            ?? throw new Xunit.Sdk.XunitException(name + " is not shown for acme-payments 2.3.0: " + api);
    }

    private ServerCall Call(string operation, string request, string response)
    {
        var (method, path) = AcmePayments.Route(operation);
        return new ServerCall(method, path, 201, request, response);
    }

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + "T" + time + "Z", "yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>A number as the story writes it, thousands apart: « 1 240 ».</summary>
    private static int Number(string written) => int.Parse(written.Replace(" ", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);

    /// <summary>Every text and number the team space shows, as its JSON writes them.</summary>
    private static IEnumerable<string> Leaves(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(property => Leaves(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Leaves),
        JsonValueKind.String => [element.GetString() ?? string.Empty],
        JsonValueKind.Number => [element.GetRawText()],
        _ => [],
    };

    /// <summary>Every text the team space shows, numbers left out.</summary>
    private static IEnumerable<string> Texts(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(property => Texts(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Texts),
        JsonValueKind.String => [element.GetString() ?? string.Empty],
        _ => [],
    };

    /// <summary>The date the counts were summed at.</summary>
    private static bool IsInstant(string text) =>
        DateTimeOffset.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:ssK", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>A word of Foundry's vocabulary: a part, a place, a rule, a class, a state (<c>request</c>, <c>value-outside-bounds</c>).</summary>
    [GeneratedRegex("^[a-z]+(-[a-z]+)*$")]
    private static partial Regex Vocabulary();

    /// <summary>A response status, the part of a response field.</summary>
    [GeneratedRegex("^[1-5][0-9]{2}$")]
    private static partial Regex Status();
}
