namespace Foundry.Domain.Design;

/// <summary>
/// The form of an observed text that may change at every call, and the Microcks expression that serves a new one each
/// time (E2.14): a date and time, a date, a UUID, a nonce, the latter only for a field whose schema lets any random text
/// of its length through. Traffic is untrusted: only a JSON string of at most <see cref="Longest"/> characters has a
/// form, told by its characters or by the ISO-8601 grammar (<see cref="IsoDateTimes"/>), whose failure only means « not
/// this form »; no pattern of a contract is run on it.
/// </summary>
internal abstract class DynamicForm
{
    /// <summary>The longest text that has a form.</summary>
    internal const int Longest = 128;

    internal static DynamicForm DateTime { get; } = new DateTimeForm();

    internal static DynamicForm Date { get; } = new DateForm();

    internal static DynamicForm Uuid { get; } = new UuidForm();

    internal static DynamicForm Nonce { get; } = new NonceForm();

    internal static DynamicForm None { get; } = new NoForm();

    private static IReadOnlyList<DynamicForm> Values { get; } = [DateTime, Date, Uuid, Nonce, None];

    /// <summary>The form of an observed value, <see cref="None"/> for any other.</summary>
    internal static DynamicForm Of(ExampleValue value)
    {
        // Stryker disable once String : "" and "Stryker was here!" fit no form (too short for a date-time, a space for a nonce): Of gives None either way
        string text = BoundedText(value) ?? "";
        return Values.FirstOrDefault(form => form.Recognises(text)) ?? None;
    }

    /// <summary>Whether that value has this form, which is one of the table.</summary>
    internal bool Holds(ExampleValue value) => this != None && Of(value) == this;

    /// <summary>The Microcks expression of a field of that schema whose first value is that one.</summary>
    internal ExampleValue? ExpressionOf(ExampleValue first, SchemaSpecification schema) =>
        BoundedText(first) is { } text ? ExpressionFor(text, schema) : null;

    /// <summary>Whether a text is exactly an expression one of these forms is written as.</summary>
    internal static bool Writes(string text) => text is DateTimeForm.Expression or DateForm.Expression or UuidForm.Expression
        || Enumerable.Range(NonceForm.Shortest, Longest - NonceForm.Shortest + 1).Any(length => NonceForm.Expression(length) == text);

    protected abstract bool Recognises(string text);

    protected abstract ExampleValue? ExpressionFor(string first, SchemaSpecification schema);

    /// <summary>The text of a JSON string of at most <see cref="Longest"/> characters.</summary>
    private static string? BoundedText(ExampleValue value) =>
        value.Json.Length <= Longest + 2 && value.IsText() && value.Text() is { Length: > 0 } text ? text : null;

    /// <summary>
    /// Whether any random text of that length fits the schema: one that declares no pattern, which is never run, no
    /// enumeration and no format, and whose length range admits it.
    /// </summary>
    private static bool AdmitsAnyText(SchemaSpecification schema, int length) =>
        schema.Pattern is null && !schema.Enumeration.Enumerates() && schema.Format is null && schema.Length.Admits(length);

    private sealed class DateTimeForm : DynamicForm
    {
        internal const string Expression = "{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}";

        protected override bool Recognises(string text) =>
            text.Length >= 20 && text.IndexOf('T', StringComparison.Ordinal) == 10
            && IsoDateTimes.IsOffsetDateTime(text);

        protected override ExampleValue? ExpressionFor(string first, SchemaSpecification schema) =>
            ExampleValue.OfText(Expression);
    }

    private sealed class DateForm : DynamicForm
    {
        internal const string Expression = "{{ now(yyyy-MM-dd) }}";

        protected override bool Recognises(string text) => text.Length == 10 && IsoDateTimes.IsLocalDate(text);

        protected override ExampleValue? ExpressionFor(string first, SchemaSpecification schema) =>
            ExampleValue.OfText(Expression);
    }

    private sealed class UuidForm : DynamicForm
    {
        internal const string Expression = "{{ uuid() }}";

        protected override bool Recognises(string text) =>
            text.Length == 36
            && Enumerable.Range(0, text.Length).All(at => IsDash(at) ? text[at] == '-' : char.IsAsciiHexDigit(text[at]));

        protected override ExampleValue? ExpressionFor(string first, SchemaSpecification schema) =>
            ExampleValue.OfText(Expression);

        private static bool IsDash(int at) => at is 8 or 13 or 18 or 23;
    }

    private sealed class NonceForm : DynamicForm
    {
        internal const int Shortest = 16;

        private const string Signs = "-_+/=";

        internal static string Expression(int length) => "{{ randomString(" + length + ") }}";

        protected override bool Recognises(string text) =>
            text.Length >= Shortest
            && text.All(character => char.IsAsciiLetterOrDigit(character) || Signs.Contains(character, StringComparison.Ordinal))
            && text.Any(char.IsAsciiDigit) && text.Any(char.IsAsciiLetter);

        protected override ExampleValue? ExpressionFor(string first, SchemaSpecification schema) =>
            AdmitsAnyText(schema, first.Length) ? ExampleValue.OfText(Expression(first.Length)) : null;
    }

    private sealed class NoForm : DynamicForm
    {
        // Stryker disable once Boolean : None is the last form of the table and the fallback of Of, so whether it recognises a text changes nothing
        protected override bool Recognises(string text) => false;

        protected override ExampleValue? ExpressionFor(string first, SchemaSpecification schema) => null;
    }
}
