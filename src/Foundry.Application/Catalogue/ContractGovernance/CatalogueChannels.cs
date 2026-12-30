using System.Text.Json.Serialization;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The channels of an Events API as the catalogue keeps them: whether Foundry could read its AsyncAPI contract, one channel per operation
/// it describes, and its servers. The shape is the one stored: its property names and their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueChannels(bool Readable, IReadOnlyList<CatalogueChannel> Channels, IReadOnlyList<CatalogueServer> Servers)
{
    /// <summary>Microcks holds no contract of the API, or one Foundry cannot read.</summary>
    public static CatalogueChannels Unreadable { get; } = new(false, [], []);

    /// <summary>The mock Microcks holds of the API, whatever Foundry could read of its contract; none in a document kept before it was read.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueEventMocks? Mocks { get; init; }

    /// <summary>The channels by the name of their operation, in their order: the first of a name is the one its page shows.</summary>
    internal ILookup<string, CatalogueChannel> ByOperation() => Channels.ToLookup(channel => channel.Operation);

    /// <summary>The servers a channel is on: those it names, in the order of the contract, or all of them.</summary>
    internal IReadOnlyList<CatalogueServer> ServersOf(CatalogueChannel channel) =>
        channel.Servers is { } named ? [.. Servers.Where(server => named.Contains(server.Name))] : Servers;
}

/// <summary>
/// An operation of an Events API on its channel: its name as Microcks names it, whether the API <c>sends</c> or <c>receives</c>, none when
/// the contract does not say, and the address of the channel, none when it gives none.
/// </summary>
public sealed record CatalogueChannel(
    string Operation, string? Direction, string? Address, IReadOnlyList<CatalogueField> Parameters, IReadOnlyList<CatalogueMessage> Messages)
{
    /// <summary>What the contract says of the channel, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>What the contract says of the operation on it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Purpose { get; init; }

    /// <summary>The names of the servers the contract gives it, which may declare none of them; none when it is on all of them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Servers { get; init; }

    /// <summary>Whether the contract refers to the channel in another file, or to one it does not hold: its messages and its servers are not known.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Unresolved { get; init; }

    /// <summary>The accesses the operation itself asks for; none when the contract says nothing of them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueAccess? Access { get; init; }

    /// <summary>Whether Foundry left it out: the contract describes more than a page can show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool TooLarge { get; init; }
}

/// <summary>A message of a channel: its name, none when the contract gives none, and its content.</summary>
public sealed record CatalogueMessage(string? Name, CatalogueContent Payload)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; init; }

    /// <summary>What the contract says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>The type of its content (<c>application/json</c>); none when the contract gives none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ContentType { get; init; }

    /// <summary>Its headers, apart from its content; none when the contract declares none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueContent? Headers { get; init; }

    /// <summary>The names the contract gives its examples, by which one Microcks holds is told to be of this message; none when it names none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? ExampleNames { get; init; }

    /// <summary>The same as its page shows it: the fields of a list named without the list, its examples apart.</summary>
    internal CatalogueMessage OnItsPage() => this with { Payload = Payload.OnItsPage(), ExampleNames = null };
}

/// <summary>
/// What a message carries: whether Foundry could read it in the contract, the type of its content, none when the contract describes none,
/// and its fields with their type and rules, those of one item for a list (<c>[].id</c>).
/// </summary>
public sealed record CatalogueContent(bool Readable, CatalogueFieldType? Type, IReadOnlyList<CatalogueField> Fields)
{
    /// <summary>The language of the schema when it is one Foundry does not detail (<c>Avro</c>, <c>Protobuf</c>, another as written); none otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Format { get; init; }

    internal CatalogueContent OnItsPage() => this with { Fields = [.. Fields.Select(field => field.OfItsItem())] };
}

/// <summary>A server of an Events API: its name, its address and its protocol, each none when the contract gives none.</summary>
public sealed record CatalogueServer(string Name, string? Address, string? Protocol)
{
    /// <summary>Whether the contract refers to it in another file, or does not hold it: nothing else of it is known.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Unresolved { get; init; }

    /// <summary>What the contract says of it, as written; none when it says nothing.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>The accesses it asks for; none when the contract says nothing of them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueAccess? Access { get; init; }
}

/// <summary>The accesses that open a server or an operation, as <see cref="CatalogueOperation.Security"/> writes them, empty when it asks for none, and whether it also opens without any.</summary>
public sealed record CatalogueAccess(IReadOnlyList<string> Security, bool SecurityOptional);
