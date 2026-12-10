using System.Text;
using System.Text.Json;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;

namespace Foundry.UnitTest.ProposedContracts;

/// <summary>
/// A recorded recette session of a flow, <c>&lt;flow&gt;.otlp.json</c> (linked from tests/Resources/reference): payment-webhooks'
/// 412 HTTP server spans on « POST /webhooks/settlements », « POST /webhooks/chargebacks » and « GET /webhooks/health »,
/// whose request bodies carry iban « FR7630006000011234567890189 » and merchantName « Boulangerie Martin »; legacy-batch's
/// calls of « POST /batches ». Read by the real OTLP JSON reader, then received as the OTLP reception receives it.
/// </summary>
internal sealed class RecordedTraffic
{
    private readonly IReadOnlyList<Span> spans;

    private RecordedTraffic(string text)
    {
        Text = text;
        spans = [.. new OtlpTraces().Spans(TraceEncoding.Json, Encoding.UTF8.GetBytes(text)).Where(span => span.Kind == SpanKind.Server)];
    }

    /// <summary>The text of the recorded session, as the Collector exported it.</summary>
    public string Text { get; }

    /// <summary>How many calls the service answered.</summary>
    public int Count => spans.Count;

    /// <summary>The recorded session of that flow.</summary>
    public static RecordedTraffic Of(string flow) => new(File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "ProposedContracts", "reference", flow + ".otlp.json")));

    /// <summary>The operations of the calls, <c>POST /webhooks/settlements</c>, each once.</summary>
    public IReadOnlyList<string> Operations()
    {
        using var session = JsonDocument.Parse(Text);
        return [.. session.RootElement.GetProperty("resourceSpans").EnumerateArray()
            .SelectMany(resource => resource.GetProperty("scopeSpans").EnumerateArray())
            .SelectMany(scope => scope.GetProperty("spans").EnumerateArray())
            .Select(span => Attribute(span, "http.request.method") + " " + Attribute(span, "url.path"))
            .Distinct()];
    }

    private static string Attribute(JsonElement span, string key) =>
        span.GetProperty("attributes").EnumerateArray().Single(attribute => attribute.GetProperty("key").GetString() == key)
            .GetProperty("value").GetProperty("stringValue").GetString()!;

    /// <summary>The session as the OTLP reception keeps it, received at that time.</summary>
    public ReceivedTraffic Received(DateTimeOffset at) => new(at, new Spans(spans).Receive(BodyAttributes.Standard()));
}
