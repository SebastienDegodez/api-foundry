using System.Text.Json;

namespace Foundry.Infrastructure.Microcks;

/// <summary>Whether a text is a message of the contract, as the two that read it do: the client that sends it, and the mock that gives it.</summary>
internal enum GrpcFit
{
    /// <summary>It is one.</summary>
    Follows,

    /// <summary>Foundry does not know: clients differ on it, or it stands on a type Foundry does not read.</summary>
    Unsure,

    /// <summary>It is none: it is refused.</summary>
    Breaks,
}

/// <summary>
/// A message of an example, as JSON: sent by a client (<c>grpcurl</c>, strict on the types), or received from the mock, which reads it with the JSON
/// format of protobuf for Java, more lenient. A text that is no JSON has no root: no client sends it, and Microcks may still read one written loosely.
/// </summary>
internal sealed class GrpcJsonText : IDisposable
{
    /// <summary>However deep, a text is JSON or not: what is made of its levels is told by the message it should be.</summary>
    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = int.MaxValue };

    private readonly JsonDocument? document;
    private readonly GrpcFit withoutRoot;

    private GrpcJsonText(string text, bool isSent)
    {
        IsSent = isSent;
        try
        {
            document = JsonDocument.Parse(text, Deep);
        }
        catch (JsonException)
        {
            withoutRoot = isSent || !text.Contains('{') ? GrpcFit.Breaks : GrpcFit.Unsure;
        }
        catch (ArgumentException)
        {
            // Half of a character, which no text of JSON holds: each reader does with it as it wants.
            withoutRoot = GrpcFit.Unsure;
        }
    }

    internal bool IsSent { get; }

    /// <summary>Its value; none when it is no JSON.</summary>
    internal JsonElement? Root => document?.RootElement;

    internal static GrpcJsonText Sent(string text) => new(text, isSent: true);

    internal static GrpcJsonText Received(string text) => new(text, isSent: false);

    /// <summary>Whether it is an object, all that can be said of it without a contract.</summary>
    internal GrpcFit AsObject() => Fit(root => root.ValueKind == JsonValueKind.Object ? GrpcFit.Follows : GrpcFit.Breaks);

    /// <summary>What this says of its value; for a text that is no JSON, what its reader does of it.</summary>
    internal GrpcFit Fit(Func<JsonElement, GrpcFit> of) => document is null ? withoutRoot : of(document.RootElement);

    public void Dispose() => document?.Dispose();

    /// <summary>The text of a JSON string; none for another value, and for one that holds half of a character (<c>"\ud800"</c>).</summary>
    internal static string? TextOf(JsonElement value)
    {
        try
        {
            return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The name of a member; none when it holds half of a character.</summary>
    internal static string? NameOf(JsonProperty member)
    {
        try
        {
            return member.Name;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
