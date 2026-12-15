namespace Foundry.Domain.Traffic;

/// <summary>
/// The callers the spans of one export name (FR-303, Q1 of #553): the <c>service.name</c> of each <c>CLIENT</c> span by
/// its trace and span id. The caller of a server span is the service of its parent client span of the same trace; failing
/// one, the service its request header <c>Foundry-Caller</c> declares; otherwise none, never a host or an address.
/// </summary>
internal sealed class SpanCallers
{
    private readonly Dictionary<SpanLink, ServiceName> clients;

    public SpanCallers(IEnumerable<Span> spans)
    {
        // Stryker disable once Linq : a GroupBy group is never empty, its First is never missing
        clients = spans
            .Where(span => span.Kind == SpanKind.Client)
            .Select(span => (Link: span.Attributes.Link(), Service: span.Attributes.ServiceName()))
            .Where(client => client.Link is not null && client.Service is not null)
            .GroupBy(client => client.Link!)
            .ToDictionary(group => group.Key, group => group.First().Service!);
    }

    /// <summary>The service that called the span of these attributes, none when no client span nor header names one.</summary>
    public ServiceName? Of(SpanAttributes server) =>
        server.ParentLink() is { } parent && clients.TryGetValue(parent, out var client) ? client : server.DeclaredCaller();
}
