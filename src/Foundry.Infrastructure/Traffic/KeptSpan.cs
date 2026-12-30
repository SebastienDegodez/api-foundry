using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// A span being read: its kind and its attributes as text, until the service of its resource is known (E2.4).
/// </summary>
internal sealed class KeptSpan(SpanKind kind, Dictionary<string, string> texts)
{
    public SpanKind Kind { get; } = kind;

    public Dictionary<string, string> Texts { get; } = texts;

    /// <summary>
    /// Gives these spans of one resource its <c>service.name</c> and its <c>service.version</c>, each span that carries its
    /// own keeping it; a span that names another service is not of the version of the resource.
    /// </summary>
    public static void Serve(IEnumerable<KeptSpan> spans, Dictionary<string, string> resource)
    {
        var service = resource.GetValueOrDefault(SpanAttributes.Service);
        var version = resource.GetValueOrDefault(SpanAttributes.Version);
        foreach (var span in spans)
        {
            var own = span.Texts.GetValueOrDefault(SpanAttributes.Service);
            if (service is not null)
            {
                span.Texts.TryAdd(SpanAttributes.Service, service);
            }

            if (version is not null && (own is null || own == service))
            {
                span.Texts.TryAdd(SpanAttributes.Version, version);
            }
        }
    }

    /// <summary>The identifiers of a span its reader keeps: its trace id, its span id and its parent's (E2.9, FR-303).</summary>
    public static IReadOnlyList<string> Identifiers { get; } = [SpanAttributes.Trace, SpanAttributes.SpanId, SpanAttributes.ParentSpanId];

    /// <summary>
    /// The attributes of a span with its own identifiers, as hexadecimal text, in place of any attribute a sender named
    /// <c>trace_id</c>, <c>span_id</c> or <c>parent_span_id</c> (E2.9, FR-303).
    /// </summary>
    public static Dictionary<string, string> Identified(Dictionary<string, string> texts, IReadOnlyDictionary<string, string> identifiers)
    {
        foreach (var name in Identifiers)
        {
            texts.Remove(name);
            if (identifiers.TryGetValue(name, out var identifier))
            {
                texts[name] = identifier;
            }
        }

        return texts;
    }

    public Span Span() => new(Kind, new SpanAttributes(Texts));
}
