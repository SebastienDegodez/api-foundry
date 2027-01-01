using System.Globalization;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The words of a method of a gRPC service, chosen as its page chooses them (webui <c>grpc.ts</c> and <c>grpcMock.ts</c>) and not yet said in a language: its
/// streams, the fields of its messages with their number, the values of its enumerations, and what its mock answers.
/// </summary>
internal static class GrpcMethodWords
{
    private const string Grpc = "ui.grpc.";

    /// <summary>Why Foundry shows nothing of the method, or of the contract of its service.</summary>
    internal static Phrase Unread(GrpcReading reading) => ChannelWords.LabelOf(Grpc + "reading.", reading);

    /// <summary>« Un message envoyé, un message reçu », or the direction of its streams.</summary>
    internal static Phrase Streams(bool sent, bool received) => ChannelWords.Label(Grpc + "stream." + (sent, received) switch
    {
        (true, true) => "both",
        (true, false) => "sent",
        (false, true) => "received",
        _ => "none",
    });

    /// <summary>« Champs de RefundRequest », and that the message is deprecated when so.</summary>
    internal static Phrase MessageHead(GrpcMessageViewModel message) => SetBackWords.Dotted([FieldsOf(message.Name), .. Abandoned(message.Deprecated)]);

    /// <summary>« Valeurs de Status », and that the enumeration is deprecated when so.</summary>
    internal static Phrase EnumerationHead(GrpcEnumerationViewModel enumeration) => SetBackWords.Dotted([ValuesOf(enumeration.Name), .. Abandoned(enumeration.Deprecated)]);

    internal static Phrase FieldsOf(string message) => ChannelWords.Label(Grpc + "fieldsOf", SetBackWords.OnOneLine(message));

    internal static Phrase ValuesOf(string enumeration) => ChannelWords.Label(Grpc + "valuesOf", SetBackWords.OnOneLine(enumeration));

    /// <summary>« Money : décrit une seule fois, ailleurs dans cette réponse ».</summary>
    internal static Phrase Elsewhere(string message) => Phrase.Label("operation.context.type.elsewhere", SetBackWords.OnOneLine(message));

    /// <summary>A field on one line of names (« amount · numéro 2 · Money · une valeur »), and that no file gives its type when so.</summary>
    internal static GrpcLine Field(GrpcFieldViewModel field) => new(
        SetBackWords.Dotted(
        [
            SetBackWords.OnOneLine(field.Name),
            .. Abandoned(field.Deprecated),
            Numbered(field.Number),
            SetBackWords.OnOneLine(field.Type),
            ChannelWords.LabelOf(Grpc + "rule.", field.Label, (field.Key ?? field.Choice) is { } of ? [SetBackWords.OnOneLine(of)] : []),
            .. field.Kind == GrpcTypeKind.Missing ? [ChannelWords.Label(Grpc + "type.missing")] : (Phrase[])[],
        ]),
        field.Description);

    /// <summary>A value of an enumeration and its number.</summary>
    internal static GrpcLine Value(GrpcValueViewModel value) =>
        new(SetBackWords.Dotted([SetBackWords.OnOneLine(value.Name), .. Abandoned(value.Deprecated), Numbered(value.Number)]), value.Description);

    /// <summary>« Le mock choisit l'exemple d'après les valeurs de ces champs : id, page. », or that it has nothing to answer, or that its examples are not known yet.</summary>
    internal static Phrase Mock(GrpcMockViewModel? mock) => mock switch
    {
        null => ChannelWords.Label(Grpc + "examples.awaited"),
        _ when !mock.Answers() => ChannelWords.Label(Grpc + "examples.none"),
        { Compared.Count: 0 } => ChannelWords.LabelOf(Grpc + "dispatch.", mock.Dispatch),
        _ => ChannelWords.LabelOf(Grpc + "dispatch.", mock.Dispatch, AnswerParts.StartOf(Compared(mock), GrpcLines.StartOfAList)),
    };

    /// <summary>Whether <see cref="Mock"/> gives only the start of the fields the mock compares.</summary>
    internal static bool CutsCompared(GrpcMockViewModel mock) => mock.Answers() && Compared(mock).Length > GrpcLines.StartOfAList;

    /// <summary>An example: its name, whether a person reviewed it, and what the mock answers to its message.</summary>
    internal static IReadOnlyList<Phrase> Example(GrpcExampleViewModel example) =>
    [
        SetBackWords.OnOneLine(example.Name),
        ChannelWords.Label(example.Reviewed ? "ui.channels.examples.reviewed" : "ui.channels.examples.notReviewed"),
        ChannelWords.LabelOf(Grpc + "answered.", example.Answered, example.Given is { } given ? [SetBackWords.OnOneLine(given)] : []),
    ];

    /// <summary>What to know before copying the call: its command when there is one, why there is none otherwise.</summary>
    internal static IReadOnlyList<Phrase> Call(GrpcMethodDetailViewModel detail) => detail switch
    {
        { Call: null } => [ChannelWords.Label(Grpc + "call.none")],
        { Call.Command: null } => [ChannelWords.Label(Grpc + "call.empty")],
        { Sent.Streamed: true } => [ChannelWords.Label(Grpc + "call.text"), ChannelWords.Label(Grpc + "call.stream")],
        _ => [ChannelWords.Label(Grpc + "call.text")],
    };

    private static string Compared(GrpcMockViewModel mock) => SetBackWords.OnOneLine(string.Join(", ", mock.Compared));

    private static Phrase Numbered(int number) => Phrase.Label("grpc.context.number", number.ToString(CultureInfo.InvariantCulture));

    private static Phrase[] Abandoned(bool deprecated) => deprecated ? [SetBackWords.Abandoned] : [];
}
