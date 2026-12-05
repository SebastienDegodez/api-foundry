using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// A span being read: its kind and its attributes as text, until the <c>service.name</c> of its resource is known (E2.4).
/// </summary>
internal sealed class KeptSpan(SpanKind kind, Dictionary<string, string> texts)
{
    public SpanKind Kind { get; } = kind;

    public Dictionary<string, string> Texts { get; } = texts;

    /// <summary>
    /// Gives these spans of one resource its <c>service.name</c>, each span that carries its own keeping it.
    /// </summary>
    public static void Serve(IEnumerable<KeptSpan> spans, Dictionary<string, string> resource)
    {
        if (!resource.TryGetValue(SpanAttributes.Service, out var service))
        {
            return;
        }

        foreach (var span in spans)
        {
            span.Texts.TryAdd(SpanAttributes.Service, service);
        }
    }

    /// <summary>
    /// The attributes of a span with its own trace id, as hexadecimal text, in place of any attribute a sender named
    /// <c>trace_id</c> (E2.9).
    /// </summary>
    public static Dictionary<string, string> Traced(Dictionary<string, string> texts, string? trace)
    {
        texts.Remove(SpanAttributes.Trace);
        if (trace is not null)
        {
            texts[SpanAttributes.Trace] = trace;
        }

        return texts;
    }

    public Span Span() => new(Kind, new SpanAttributes(Texts));
}
