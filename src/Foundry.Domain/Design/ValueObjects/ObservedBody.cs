using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A body observed in traffic and its media type: JSON when its media type says so, else written as one JSON string
/// (E2.3).
/// </summary>
public sealed record ObservedBody(string Content, MediaType MediaType)
{
    private const string Json = "json";

    /// <summary>
    /// The value <c>schema.inference v1</c> reads in it: a JSON body as <see cref="BodyReader"/> reads it, none when
    /// unreadable; any other body a string.
    /// </summary>
    internal IBodyValue? Inferred() =>
        PlainText.LowerCaseRoot(MediaType.Value).Contains(Json, StringComparison.Ordinal)
            ? BodyReader.Read(Content)
            : new BodyScalar(ObservedKind.String);

    internal ExampleValue Value() =>
        MediaType.Value.Contains(Json, StringComparison.Ordinal) ? new ExampleValue(PlainText.Strip(Content)) : ExampleValue.OfText(Content);
}
