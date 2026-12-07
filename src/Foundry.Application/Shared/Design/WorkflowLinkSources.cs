using System.Globalization;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The links of a workflow other than the contract's (E3.4), for the workflows of scenarios and of journeys alike: those
/// the team declares in its dictionary, and those the domain deduces from the <c>Location</c> headers of the team space's
/// traffic (at most <see cref="LocationLinks.MostCalls"/> exchanges read). Reads only this team space (§11 Isolation).
/// </summary>
internal sealed class WorkflowLinkSources(RetrieveTeamLinksUseCase teamLinks, ListObservedExchangesUseCase observedExchanges)
{
    private const string Location = "location";

    private readonly TeamDeclaredLinks declaredLinks = new(teamLinks);

    /// <summary>The exchanges the team space keeps, in the order they were kept.</summary>
    internal IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => observedExchanges.List(teamSpaceId);

    /// <summary>The links the <c>Location</c> headers of these exchanges show.</summary>
    internal static DeducedLinks Deduced(WorkflowContract contract, IReadOnlyList<ObservedExchange> exchanges) =>
        LocationLinks.Deduce(contract.Operations, Calls(exchanges));

    /// <summary>
    /// The exchanges whose success response carries a <c>Location</c> on the host it reached, the most recent
    /// <see cref="LocationLinks.MostCalls"/>, oldest first.
    /// </summary>
    private static List<LocationCall> Calls(IReadOnlyList<ObservedExchange> exchanges)
    {
        var recent = new Queue<LocationCall>();
        foreach (var call in exchanges.Where(exchange => exchange.Status / 100 == 2).Select(Located).OfType<LocationCall>())
        {
            Keep(recent, call);
        }

        return [.. recent];
    }

    private static void Keep(Queue<LocationCall> recent, LocationCall call)
    {
        recent.Enqueue(call);
        if (recent.Count > LocationLinks.MostCalls)
        {
            recent.Dequeue();
        }
    }

    private static LocationCall? Located(ObservedExchange exchange) =>
        exchange.ResponseHeaders.GetValueOrDefault(Location) is { } location && OnItsHost(location, exchange.Host)
            ? new LocationCall(new CallTarget(exchange.Method, exchange.Path), new LocatedAnswer(location, exchange.ResponseBody ?? string.Empty))
            : null;

    /// <summary>
    /// Whether a <c>Location</c> names a resource of the host the exchange reached: a path (<c>/orders/ORD-1</c>), or a
    /// network-path reference (<c>//api.shop.test/orders/ORD-1</c>) or an absolute URL whose host is that one, known, an
    /// IPv6 host in brackets included; another API's resource never links two operations of this contract.
    /// </summary>
    internal static bool OnItsHost(string location, string? host)
    {
        var written = PlainText.Strip(location);
        if (written.StartsWith('/') && !written.StartsWith("//", StringComparison.Ordinal))
        {
            return true;
        }

        return HostOf(written) is { } named && host is not null && HostOf("//" + host) is { } reached && string.Equals(named, reached, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The host of a URI, absolute or network-path (<c>//host/…</c>); none when the text is no URI or names no host.</summary>
    private static string? HostOf(string text) =>
        Uri.TryCreate(text.StartsWith("//", StringComparison.Ordinal) ? "http:" + text : text, UriKind.Absolute, out var uri) && uri.Host.Length != 0 ? uri.Host : null;

    /// <summary>The links the team declares whose operation and target the contract holds, of origin <c>dictionary</c>.</summary>
    internal ProducerLinks Declared(TeamSpaceId teamSpaceId, WorkflowContract contract) => declaredLinks.Of(teamSpaceId, contract);
}
