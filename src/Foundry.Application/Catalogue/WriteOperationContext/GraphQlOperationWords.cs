using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of an operation of a GraphQL API, chosen as its page chooses them (webui <c>graphQl.ts</c> and <c>graphQlMock.ts</c>) and not yet said
/// in a language: its arguments and its fields, what their types stand for, and what its mock answers.
/// </summary>
internal static class GraphQlOperationWords
{
    private const string GraphQl = "ui.graphql.";
    private const string Inset = "  ";

    /// <summary>Why Foundry shows nothing of the operation, or of the operations.</summary>
    internal static Phrase Unread(GraphQlReading reading) => ChannelWords.LabelOf(GraphQl + "reading.", reading);

    /// <summary>What an operation gives: its type as the schema writes it and whether it may be null, then what it stands for unless <paramref name="elsewhere"/> says it.</summary>
    internal static IReadOnlyList<Phrase> Result(GraphQlFieldViewModel result, bool elsewhere) => [Dotted(result.Type, Nullable(result)), .. StandsFor(result, elsewhere)];

    /// <summary>What stands above the fields of a type to read: « Champs de Film », then what the schema says of it.</summary>
    internal static IReadOnlyList<Phrase> TypeHead(GraphQlTypeViewModel type) => [TypeName(type), .. Described(type.Description)];

    internal static Phrase TypeName(GraphQlTypeViewModel type) => ChannelWords.Label(GraphQl + "fieldsOf", type.Name);

    /// <summary>
    /// A field or an argument on one line of names alone (« title · String! · jamais vide »), then under it, each announced by its label, what the schema says of
    /// it: no text of a schema is read as another field, nor as a word of Foundry on this one. The values or the types its type stands for are named unless <paramref name="elsewhere"/> gives them.
    /// </summary>
    internal static IReadOnlyList<Phrase> Field(GraphQlFieldViewModel field, bool elsewhere) =>
    [
        Dotted([field.Name, .. field.Deprecation is null ? [] : (Phrase[])[Abandoned], field.Type, Nullable(field)]),
        .. Described(field.Description),
        .. string.IsNullOrEmpty(field.Deprecation) ? [] : (Phrase[])[Under(GraphQl + "deprecation.reason", field.Deprecation)],
        .. field.Default is { } value ? [Under("ui.operations.meaning.default", value)] : (Phrase[])[],
        .. StandsFor(field, elsewhere),
        .. field.Arguments.Count > 0 ? [Under(GraphQl + "arguments", string.Join(", ", field.Arguments))] : (Phrase[])[],
    ];

    /// <summary>« Abandonné ».</summary>
    internal static Phrase Abandoned { get; } = ChannelWords.Label("ui.operations.meaning.deprecated");

    /// <summary>How the mock chooses its answer and what this one holds, or that it has nothing to answer, or that its examples are not known yet.</summary>
    internal static IReadOnlyList<Phrase> Mock(GraphQlMockViewModel? mock) => mock switch
    {
        null => [ChannelWords.Label(GraphQl + "examples.awaited")],
        _ when !mock.Answers() => [ChannelWords.Label(GraphQl + "examples.none")],
        _ => [ChannelWords.LabelOf(GraphQl + "mock.", mock.Dispatch), ChannelWords.Label(GraphQl + "mock.fields")],
    };

    /// <summary>An example: its name, whether a person reviewed it, and what the mock answers to its call.</summary>
    internal static IReadOnlyList<Phrase> Example(GraphQlExampleViewModel example) =>
    [
        OnOneLine(example.Name),
        ChannelWords.Label(example.Reviewed ? "ui.channels.examples.reviewed" : "ui.channels.examples.notReviewed"),
        ChannelWords.LabelOf(GraphQl + "answered.", example.Answered, example.Given is { } given ? [OnOneLine(given)] : []),
    ];

    /// <summary>What stands above the call: its values are examples to replace, by those of an example above when the mock knows no other and one is written.</summary>
    internal static Phrase CallNote(GraphQlMockViewModel? mock, bool written) =>
        ChannelWords.Label(GraphQl + (written && mock?.Dispatch == GraphQlDispatch.Arguments ? "call.ofExamples" : "call.text"));

    /// <summary>What the schema says of the type of a field, the values of an enumeration with the meaning of each it describes, or the types of a union or of an interface.</summary>
    private static IEnumerable<Phrase> StandsFor(GraphQlFieldViewModel field, bool elsewhere) => elsewhere
        ? [Under("graphql.context.type.elsewhere", new GraphQlTypeReference(field.Type).Named())]
        :
    [
        .. field.TypeDescription is { } said ? [Under(GraphQl + "meaning", new GraphQlTypeReference(field.Type).Named(), said)] : (Phrase[])[],
        .. field.Values.Count > 0 ? [Beneath(ChannelWords.Label(GraphQl + "values", Phrase.Separated(", ", field.Values.Select(Value))))] : (Phrase[])[],
        .. field.Values.Where(value => value.Description is not null).Select(value => Under(GraphQl + "meaning", value.Value, value.Description!)),
        .. field.OneOf.Count > 0 ? [Under(GraphQl + "oneOf", string.Join(", ", field.OneOf))] : (Phrase[])[],
    ];

    private static Phrase Value(GraphQlValueViewModel value) => value.Deprecated ? ChannelWords.Label(GraphQl + "value.deprecated", value.Value) : value.Value;

    private static Phrase Nullable(GraphQlFieldViewModel field) => ChannelWords.Label(GraphQl + (field.Nullable ? "nullable" : "required"));

    private static Phrase[] Described(string? description) =>
        description is null ? [] : [Beneath(ChannelWords.Line("ui.operations.meaning.description", SetBack(description)))];

    /// <summary>Texts of the schema under the line they complete, in this label.</summary>
    private static Phrase Under(string label, params string[] texts) => Beneath(ChannelWords.Label(label, [.. texts.Select(text => Phrase.Text(SetBack(text)))]));

    private static Phrase Beneath(Phrase line) => Phrase.Joined(Inset, line);

    /// <summary>A text of the schema, its next lines set back further than any line of Foundry.</summary>
    private static string SetBack(string text) => text.ReplaceLineEndings("\n" + Inset + Inset);

    private static string OnOneLine(string text) => text.ReplaceLineEndings(" ");

    private static Phrase Dotted(params Phrase[] parts) => Phrase.Separated(ChannelWords.Label("ui.operations.separator"), parts);
}
