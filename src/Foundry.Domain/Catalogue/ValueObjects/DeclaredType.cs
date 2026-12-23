using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The type and the format the contract declares for a query parameter or a member of a body, which give the .NET type of the
/// property Kiota generates for it: <c>Guid?</c>, <c>DateTimeOffset?</c>, <c>Date?</c>, <c>decimal?</c>…
/// </summary>
public sealed record DeclaredType(string? Kind, string? Format)
{
    private const string Text = "string";
    private const string Moment = "date-time";

    /// <summary>
    /// This value as the property takes it (<c>Guid.Parse("…")</c>, <c>DateTimeOffset.Parse("…")</c>, <c>450.25M</c>); the
    /// value as it is when the property takes it so, or when it is not one of this type.
    /// </summary>
    public CallValue Applied(CallValue value) => value switch
    {
        CallText text => Typed(WrittenText(text.Text), value),
        CallLiteral literal => Typed(WrittenNumber(literal.Text), value),
        _ => value,
    };

    private static CallValue Typed(string? written, CallValue value) => written is null ? value : new CallLiteral(written);

    private string? WrittenText(string text) => IsMoment() ? MomentOf(text) : Indexer() switch
    {
        null or KiotaIndexer.Text => null,
        KiotaIndexer.Uuid => UuidOf(text),
        { } indexer => indexer.Value(text),
    };

    /// <summary>A number of JSON is a <c>double</c> in C#, which a <c>float</c> or a <c>decimal</c> does not take without its suffix.</summary>
    private string? WrittenNumber(string number) => Indexer() switch
    {
        KiotaIndexer.SingleFraction => number + "F",
        KiotaIndexer.DecimalFraction => number + "M",
        _ => null,
    };

    /// <summary>Whatever its case: a property holds the value, where an indexer must send the very text of the example.</summary>
    private static string? UuidOf(string text) => Guid.TryParse(text, out _) ? "Guid.Parse(" + CallText.Quoted(text) + ")" : null;

    private KiotaIndexer? Indexer() => KiotaIndexers.Of(Kind, Format);

    private bool IsMoment() => Kind is Text or null && string.Equals(Format, Moment, StringComparison.OrdinalIgnoreCase);

    private static string? MomentOf(string text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, out _) ? "DateTimeOffset.Parse(" + CallText.Quoted(text) + ")" : null;
}
