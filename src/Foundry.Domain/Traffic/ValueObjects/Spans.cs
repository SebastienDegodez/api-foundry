namespace Foundry.Domain.Traffic;

/// <summary>The spans of one OTLP export, in the order the sender wrote them.</summary>
public sealed class Spans(IEnumerable<Span> spans)
{
    private readonly Span[] spans = [.. spans];

    /// <summary>How many spans the export holds.</summary>
    public SpanCount Count() => new(spans.Length);

    /// <summary>
    /// What the export gives: one exchange per HTTP server span, its bodies read from the team's body attributes and its
    /// caller from the client spans of the same export (FR-303), and the count of every other span, ignored (E2.2, E2.7).
    /// </summary>
    public Reception Receive(BodyAttributes bodies)
    {
        var callers = new SpanCallers(spans);
        var exchanges = new Exchanges(spans.Select(span => span.Exchange(bodies, callers)).OfType<Exchange>());
        return new Reception(exchanges, new IgnoredSpans(spans.Length - exchanges.Count));
    }
}
