namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The contract of a gRPC service (FR-101, FR-103), published by Contract governance as plain records: its methods, and the messages and the
/// enumerations they lead to, each once, named in full after a dot (<c>.acme.payments.v1.RefundRequest</c>).
/// </summary>
public sealed record ContractGrpc(IReadOnlyList<DescribedGrpcMethod> Methods, IReadOnlyList<DescribedGrpcMessage> Messages, IReadOnlyList<DescribedGrpcEnumeration> Enumerations)
{
    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;

    /// <summary>The files its file imports and those they import in turn, those of Google left out, which every client has.</summary>
    public IReadOnlyList<string> Imports { get; init; } = [];

    /// <summary>The files imported that the contract does not hold: a type of theirs cannot be described.</summary>
    public IReadOnlyList<string> MissingFiles { get; init; } = [];
}

/// <summary>What a <c>.proto</c> file says of one of its parts: its comment, none when it has none, and whether it is deprecated.</summary>
public sealed record DescribedGrpcWords(string? Description, bool Deprecated)
{
    public static DescribedGrpcWords None { get; } = new(null, false);
}

/// <summary>A method: its name, and what goes each way.</summary>
public sealed record DescribedGrpcMethod(string Name, DescribedGrpcFlow Sent, DescribedGrpcFlow Received)
{
    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;
}

/// <summary>The message that goes one way, and whether any number of them follow one another (<c>stream</c>).</summary>
public sealed record DescribedGrpcFlow(string Type, bool Streamed);

/// <summary>A message, its fields in the order of the file, and what it keeps for no field (<c>4</c>, <c>10 to 12</c>, <c>currency</c>).</summary>
public sealed record DescribedGrpcMessage(string Name, IReadOnlyList<DescribedGrpcField> Fields, IReadOnlyList<string> Reserved)
{
    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;
}

/// <summary>How many times a message gives a field.</summary>
public enum DescribedGrpcLabel
{
    Singular,
    Optional,
    Required,
    Repeated,
    Map,
    OneOf,
}

/// <summary>A field of a message: the scalar it holds (<c>string</c>), or the full name of a message or of an enumeration.</summary>
public sealed record DescribedGrpcField(string Name, int Number, string Type, DescribedGrpcLabel Label)
{
    /// <summary>The type of the keys of a map, or the name of the exclusive choice the field is part of; none for another one.</summary>
    public string? Of { get; init; }

    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;
}

/// <summary>An enumeration and its values, in the order of the file.</summary>
public sealed record DescribedGrpcEnumeration(string Name, IReadOnlyList<DescribedGrpcValue> Values)
{
    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;
}

public sealed record DescribedGrpcValue(string Name, int Number)
{
    public DescribedGrpcWords Words { get; init; } = DescribedGrpcWords.None;
}
