namespace Foundry.Application.Catalogue;

/// <summary>A field of a message or a value of an enumeration: what stands on its line, and what the contract says of it under it.</summary>
internal sealed record GrpcLine(Phrase Names, string? Description);

/// <summary>
/// The fields of a message of a <c>.proto</c> file, or the values of an enumeration, written as one block, and the ways to shorten it (<see cref="ICutLines"/>): what
/// stands above them, what the contract says of the whole, then the numbers and the names a message keeps for no field.
/// </summary>
internal sealed record GrpcLines(Phrase Title, string? Description, IReadOnlyList<GrpcLine> Lines) : ICutLines
{
    /// <summary>The characters given of a long list of numbers and names.</summary>
    internal const int StartOfAList = 500;

    /// <summary>The numbers and the names kept for no field; none when there are none.</summary>
    private string? Reserved { get; init; }

    /// <summary>What counts the lines left out.</summary>
    private string LeftOutLabel { get; init; } = "ui.grpc.leftOut.fields";

    private int LeftOut { get; init; }

    private IReadOnlyList<Phrase> Shortenings { get; init; } = [];

    public int Count => Lines.Count;

    /// <summary>None: an enumeration is given apart from the messages that name it.</summary>
    public IEnumerable<string> Describes => [];

    public IReadOnlyList<Phrase> Notes =>
    [
        .. Lines.Count + LeftOut == 0 ? (Phrase[])[Phrase.Label("ui.grpc.noField")] : [],
        .. Shortenings,
        .. LeftOut > 0 ? (Phrase[])[Phrase.Label(LeftOutLabel, OperationContextWords.Count(LeftOut))] : [],
    ];

    internal static GrpcLines Of(GrpcMessageViewModel message) => new(GrpcMethodWords.MessageHead(message), message.Description, [.. message.Fields.Select(GrpcMethodWords.Field)])
    {
        Reserved = message.Reserved.Count > 0 ? string.Join(", ", message.Reserved) : null,
        LeftOut = message.LeftOut,
    };

    internal static GrpcLines Of(GrpcEnumerationViewModel enumeration) =>
        new(GrpcMethodWords.EnumerationHead(enumeration), enumeration.Description, [.. enumeration.Values.Select(GrpcMethodWords.Value)]) { LeftOutLabel = "grpc.context.values.leftOut" };

    public ICutLines WithoutDescriptions() => this with
    {
        Description = null,
        Lines = [.. Lines.Select(line => line with { Description = null })],
        Shortenings = Description is not null || Lines.Any(line => line.Description is not null) ? [Phrase.Label("grpc.context.descriptions.cut")] : [],
    };

    public ICutLines WithShortLists() => Reserved is { Length: > StartOfAList } reserved
        ? this with { Reserved = AnswerParts.StartOf(reserved, StartOfAList), Shortenings = [.. Shortenings, Phrase.Label("grpc.context.lists.cut")] }
        : this;

    public ICutLines First(int count) => this with { Lines = [.. Lines.Take(count)], LeftOut = LeftOut + Lines.Count - count };

    public IReadOnlyList<Phrase> Written(IReadOnlySet<string> described) =>
    [
        Title,
        .. SetBackWords.Described(Description),
        .. Lines.SelectMany(line => SetBackWords.Described(line.Description).Prepend(line.Names)),
        .. Reserved is { } reserved ? (Phrase[])[Phrase.Label("ui.grpc.reserved", reserved)] : [],
    ];
}
