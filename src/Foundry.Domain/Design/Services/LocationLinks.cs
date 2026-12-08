using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Deduces the links the <c>Location</c> header of the traffic shows (E3.4), pure and deterministic. Each observed call
/// (at most <see cref="MostCalls"/>) belongs to the operation of the contract its method and path match; the path of its
/// <c>Location</c> (a path, or that of an absolute URL, without query nor fragment, at most <see cref="LongestLocation"/>
/// characters) matched against the contract's <c>GET</c> operations names the operation it leads to, another than the one
/// called. Each path parameter of that target is fed by the top-level member of the call's response body (at most
/// <see cref="LongestBody"/> characters read) that holds the identifier the <c>Location</c> names at its place
/// (<c>$response.body#/id</c>): a runtime expression cannot cut a header, so the identifier is taken where the body gives
/// it. One link per operation and target, each parameter's expression the one most calls agree on, the first observed on a
/// tie, counted by the calls whose <c>Location</c> named that target and whose body fed at least one of its parameters. A
/// member whose name is not plain or reads as a value feeds nothing: only names leave the deduction, never an observed value
/// (§11 Données).
/// </summary>
public static partial class LocationLinks
{
    public const int MostCalls = 1000;
    internal const int LongestLocation = 2048;
    internal const int LongestBody = 64 * 1024;

    private const string Read = "GET";
    private const string Root = "/";
    private const string Body = "$response.body#/";

    private static readonly PathDecisions NoDecision = new([]);

    public static DeducedLinks Deduce(WorkflowOperations operations, IReadOnlyList<LocationCall> calls)
    {
        var templates = new OperationTemplates(operations.Operations.Select(operation => operation.Key));
        var tallies = new OrderedDictionary<StepChain, LinkTally>();
        var sightings = calls.Take(MostCalls).Select(call => SightingOf(templates, call)).OfType<Sighting>()
            .Where(seen => seen.Parameters.Count > 0);
        foreach (var seen in sightings)
        {
            Count(tallies, seen);
        }

        return new DeducedLinks(tallies.Select(entry => Deduced(operations, entry.Key, entry.Value)).ToValueList());
    }

    /// <summary>
    /// The path a <c>Location</c> names: itself when it is a path, the path of an absolute URL or of a network-path
    /// reference (<c>//host/orders/A</c>), its host a name or a bracketed IPv6 address (<c>[::1]</c>), <c>/</c> when it has
    /// none; without query nor fragment.
    /// </summary>
    internal static string? Path(string location)
    {
        var written = location.Trim();
        return written.Length > LongestLocation
            ? null
            : new[] { Relative(), Absolute() }.Select(pattern => pattern.Match(written)).FirstOrDefault(matched => matched.Success)
                is { } found
                ? (found.Groups[1].Success ? found.Groups[1].Value : Root)
                : null;
    }

    private static void Count(OrderedDictionary<StepChain, LinkTally> tallies, Sighting seen)
    {
        if (!tallies.TryGetValue(seen.Chain, out var tally))
        {
            tally = new LinkTally();
            tallies[seen.Chain] = tally;
        }

        tally.Count(seen.Parameters);
    }

    /// <summary>The call's operation and the <c>GET</c> operation its <c>Location</c> names, matched as a <c>GET</c> of that path.</summary>
    private static Sighting? SightingOf(OperationTemplates templates, LocationCall call) =>
        templates.Match(call.Call, NoDecision) is { } producer
        && Path(Located(call)) is { } path
        && templates.Match(new CallTarget(Read, path), NoDecision) is { } target
        && !target.Operation.Equals(producer.Operation)
            ? new Sighting(new StepChain(producer.Operation, target.Operation), Expressions(target.Values, call.Answer.Body))
            : null;

    /// <summary>The <c>Location</c> a call answered; a missing one is refused.</summary>
    // Stryker disable once String : exception message, never shown
    private static string Located(LocationCall call) =>
        call.Answer.Location ?? throw new ArgumentNullException(nameof(call), "A located call answers a Location header");

    /// <summary>For each path parameter of the target, the member of the body that holds the value the <c>Location</c> gives it.</summary>
    private static OrderedDictionary<string, string> Expressions(PathValues values, string? body)
    {
        // Stryker disable once String : exception message, never shown
        var members = Members(body ?? throw new ArgumentNullException(nameof(body), "A located answer carries a body"));
        var found = values.Names()
            .Select(name => (Name: name, Member: values.Value(name) is { } value ? Member(members, value) : null))
            .Where(pair => pair.Member is not null);
        return OrderedMaps.Copy(found.Select(pair => KeyValuePair.Create(pair.Name, Body + pair.Member)));
    }

    private static JsonMembers Members(string body)
    {
        if (body.Length > LongestBody)
        {
            // Stryker disable once String : JsonMembers.Of gives no member for any text that does not open an object, "" as any other
            return JsonMembers.Of(string.Empty);
        }

        try
        {
            return JsonMembers.Of(body);
        }
        catch (Exception malformed) when (malformed is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            // Stryker disable once String : JsonMembers.Of gives no member for any text that does not open an object, "" as any other
            return JsonMembers.Of(string.Empty);
        }
    }

    /// <summary>The first plain member whose value is that identifier.</summary>
    private static string? Member(JsonMembers members, string identifier) =>
        members.Names().Select(quoted => quoted[1..^1])
            .Where(name => MemberName().IsMatch(name) && SafeName.Writable(name))
            .FirstOrDefault(name => members.Member(name) is { } value && Holds(value, identifier));

    /// <summary>Whether a member's JSON value is that identifier, as text or as a number.</summary>
    private static bool Holds(string value, string identifier) =>
        value == JsonMembers.Quoted(identifier) || (WholeNumber().IsMatch(identifier) && value == identifier);

    private static DeducedLink Deduced(WorkflowOperations operations, StepChain chain, LinkTally tally)
    {
        var identifier = operations.Find(chain.Consumer)?.Identifier() is { } named && StepGrounding.Plain(named) ? named : null;
        return new DeducedLink(
            new ProducerLink(
                chain.Producer,
                new TracedLink(new ContractLink(new LinkTarget(identifier, chain.Consumer), tally.Chosen().ToValueList()), LinkSource.Location)),
            tally.Calls());
    }

    /// <summary>One call whose <c>Location</c> named a target: the operations, and the expression found for each parameter.</summary>
    private sealed record Sighting(StepChain Chain, OrderedDictionary<string, string> Parameters);

    /// <summary>The calls of one operation whose <c>Location</c> named one target.</summary>
    private sealed class LinkTally
    {
        private readonly List<OrderedDictionary<string, string>> sightings = [];

        internal void Count(OrderedDictionary<string, string> parameters) => sightings.Add(parameters);

        internal int Calls() => sightings.Count;

        /// <summary>Each parameter's expression most calls agree on, the first on a tie.</summary>
        internal IReadOnlyList<LinkParameter> Chosen()
        {
            var votes = new OrderedDictionary<string, OrderedDictionary<string, int>>();
            foreach (var seen in sightings)
            {
                Vote(votes, seen);
            }

            return [.. votes.Select(vote => new LinkParameter(vote.Key, MostSeen(vote.Value)))];
        }

        private static void Vote(OrderedDictionary<string, OrderedDictionary<string, int>> votes, OrderedDictionary<string, string> seen)
        {
            foreach (var (name, expression) in seen)
            {
                Merge(votes, name, expression);
            }
        }

        private static void Merge(OrderedDictionary<string, OrderedDictionary<string, int>> votes, string name, string expression)
        {
            if (!votes.TryGetValue(name, out var expressions))
            {
                expressions = [];
                votes[name] = expressions;
            }

            expressions.TryGetValue(expression, out var count);
            expressions[expression] = unchecked(count + 1);
        }

        private static string MostSeen(OrderedDictionary<string, int> expressions) =>
            expressions.Aggregate((best, next) => next.Value > best.Value ? next : best).Key;
    }

    /// <summary>A path, its query and fragment apart.</summary>
    [GeneratedRegex(@"\A(/(?:[^/?#](?>[^?#]*))?)(?:[?#].*)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Relative();

    /// <summary>An absolute URL or a network-path reference: its path, its query and fragment apart.</summary>
    [GeneratedRegex(
        @"\A(?:[A-Za-z][A-Za-z0-9+.\-]*:)?//(?:\[(?>[0-9A-Fa-f:.]+)\]|(?>[^/?#\[\]]*))(?::(?>[0-9]*))?(/[^?#]*)?(?:[?#].*)?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex Absolute();

    [GeneratedRegex(@"\A[A-Za-z0-9_\-]{1,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex MemberName();

    [GeneratedRegex(@"\A-?[0-9]{1,18}\z", RegexOptions.CultureInvariant)]
    private static partial Regex WholeNumber();
}
