using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract of a gRPC service as the catalogue keeps it: whether Foundry could read it, its methods, and each message and enumeration they
/// lead to, once, so that what is kept never grows beyond the contract whatever names whatever. The shape is the one stored: its property
/// names and their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueGrpc(
    bool Readable, IReadOnlyList<CatalogueGrpcMethod> Methods, IReadOnlyList<CatalogueGrpcMessage> Messages, IReadOnlyList<CatalogueGrpcEnumeration> Enumerations)
{
    /// <summary>Microcks holds no contract of the service, or one Foundry cannot read.</summary>
    public static CatalogueGrpc Unreadable { get; } = new(false, [], [], []);

    /// <summary>What the file says of the service, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    /// <summary>The files its file imports and those they import in turn, those of Google left out; none when it imports none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Imports { get; init; }

    /// <summary>The files imported that Microcks does not hold; none when it holds them all.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? MissingFiles { get; init; }

    /// <summary>The mock of each method, whether the contract was read or not; none when it was kept before the examples were, or when Microcks told nothing of them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CatalogueGrpcMock>? Mocks { get; init; }

    /// <summary>The types of the domain; a field kept by a later version in a way Foundry does not know is left out.</summary>
    internal GrpcTypes Types() => new(Messages.Select(message => message.ToMessage()), Enumerations.Select(enumeration => enumeration.ToEnumeration()));

    /// <summary>The method of that name; none when the contract does not describe it.</summary>
    internal GrpcMethod? Method(string name) => Methods.FirstOrDefault(method => method.Name == name)?.ToMethod();
}

/// <summary>A method: its name, the full names of the messages sent and received (<c>.acme.payments.v1.RefundRequest</c>), and which come in a stream.</summary>
public sealed record CatalogueGrpcMethod(string Name, string Sent, string Received)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SentInStream { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ReceivedInStream { get; init; }

    /// <summary>What the file says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    internal GrpcMethod ToMethod() => new(new(Name, new(Description, Deprecated)), new(new(Sent, SentInStream), new(Received, ReceivedInStream)));
}

/// <summary>A message: its full name, its fields, and the numbers and the names it keeps for no field, none when it keeps none.</summary>
public sealed record CatalogueGrpcMessage(string Name, IReadOnlyList<CatalogueGrpcField> Fields)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Reserved { get; init; }

    /// <summary>What the file says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    internal GrpcMessage ToMessage() =>
        new(new(Name, new(Description, Deprecated)), new([.. Fields.Select(field => field.ToField()).OfType<GrpcField>()], [.. Reserved ?? []]));
}

/// <summary>
/// A field: its name, its number, the scalar, the message or the enumeration it holds, how many times (<c>singular</c>, <c>optional</c>,
/// <c>required</c>, <c>repeated</c>, <c>map</c>, <c>oneOf</c>), and of what: the type of the keys of a map, or the name of the exclusive choice.
/// </summary>
public sealed record CatalogueGrpcField(string Name, int Number, string Type, string Label)
{
    /// <summary>The labels as they are kept.</summary>
    internal static readonly IReadOnlyDictionary<string, GrpcLabel> Labels = new Dictionary<string, GrpcLabel>(StringComparer.Ordinal)
    {
        ["singular"] = GrpcLabel.Singular,
        ["optional"] = GrpcLabel.Optional,
        ["required"] = GrpcLabel.Required,
        ["repeated"] = GrpcLabel.Repeated,
        ["map"] = GrpcLabel.Map,
        ["oneOf"] = GrpcLabel.OneOf,
    };

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Of { get; init; }

    /// <summary>What the file says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    internal GrpcField? ToField() => Labels.TryGetValue(Label, out var label)
        ? new GrpcField(new(Name, new(Description, Deprecated)), new(Number, new(Type, new(label, Of))))
        : null;
}

/// <summary>An enumeration: its full name, and its values.</summary>
public sealed record CatalogueGrpcEnumeration(string Name, IReadOnlyList<CatalogueGrpcValue> Values)
{
    /// <summary>What the file says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    internal GrpcEnumeration ToEnumeration() => new(new(Name, new(Description, Deprecated)), [.. Values.Select(value => value.ToValue())]);
}

/// <summary>A value of an enumeration, and its number.</summary>
public sealed record CatalogueGrpcValue(string Name, int Number)
{
    /// <summary>What the file says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    internal GrpcValue ToValue() => new(new(Name, new(Description, Deprecated)), Number);
}
