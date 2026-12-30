namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The channels an AsyncAPI contract describes (FR-101, FR-103), published by Contract governance as plain records: one per operation,
/// what the API does on a channel, and the servers the contract declares.
/// </summary>
public sealed record ContractChannels(IReadOnlyList<DescribedChannel> Channels, IReadOnlyList<DescribedServer> Servers);

/// <summary>What the API does on a channel, whatever the version of the contract.</summary>
public enum ChannelDirection
{
    /// <summary>The contract does not say.</summary>
    Unsaid,

    /// <summary>The API sends the messages: <c>subscribe</c> in AsyncAPI 2, written from its client's side, <c>send</c> in AsyncAPI 3.</summary>
    Sends,

    /// <summary>The API receives the messages: <c>publish</c> in AsyncAPI 2, <c>receive</c> in AsyncAPI 3.</summary>
    Receives,
}

/// <summary>
/// An operation of an AsyncAPI contract, named as Microcks names it (<c>SUBSCRIBE orders/created</c>, <c>SEND sendOrderCreated</c>),
/// with the direction and the address of its channel, none when the contract gives none.
/// </summary>
public sealed record DescribedChannel(string Operation, ChannelDirection Direction, string? Address)
{
    /// <summary>What the contract says of the channel, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>What the contract says of the operation on it, as written; none when it says nothing.</summary>
    public string? Purpose { get; init; }

    /// <summary>The parameters of its address, each at the place <c>path</c>.</summary>
    public IReadOnlyList<DescribedField> Parameters { get; init; } = [];

    /// <summary>The messages it carries for this operation, in the order of the contract.</summary>
    public IReadOnlyList<DescribedMessage> Messages { get; init; } = [];

    /// <summary>The names of the servers it is on; none when it names none, and is on all of them.</summary>
    public IReadOnlyList<string>? Servers { get; init; }

    /// <summary>Whether the contract refers to its channel in another file, or to one it does not hold: its messages and its servers are not known.</summary>
    public bool Unresolved { get; init; }

    /// <summary>What the operation itself asks to be opened; none when it says nothing of it.</summary>
    public DescribedAccess? Access { get; init; }

    /// <summary>Whether Foundry could read it: not once the contract is beyond the bounds of a description.</summary>
    public bool Readable { get; init; } = true;
}

/// <summary>A message of a channel: its name, none when the contract gives none, and what it carries.</summary>
public sealed record DescribedMessage(string? Name, DescribedContent Payload)
{
    public string? Title { get; init; }

    /// <summary>What the contract says of it, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>The type of its content (<c>application/json</c>); none when the contract gives none.</summary>
    public string? ContentType { get; init; }

    /// <summary>Its headers; none when the contract declares none.</summary>
    public DescribedContent? Headers { get; init; }

    /// <summary>The names the contract gives its examples, one it leaves unnamed left out.</summary>
    public IReadOnlyList<string> ExampleNames { get; init; } = [];
}

/// <summary>What a message carries: the type of its content, none when the contract describes none, and its fields, those of one item for a list (<c>[].id</c>).</summary>
public sealed record DescribedContent(DescribedType? Type, IReadOnlyList<DescribedField> Fields)
{
    /// <summary>No content is described.</summary>
    public static DescribedContent None { get; } = new(null, []);

    /// <summary>The language of the schema when it is one Foundry does not detail (<c>Avro</c>, <c>Protobuf</c>, another as written); none for a JSON Schema.</summary>
    public string? Format { get; init; }

    /// <summary>Whether Foundry could read it: not when it is in another file, nested too deep, or beyond the bound of a description.</summary>
    public bool Readable { get; init; } = true;
}

/// <summary>A server of an AsyncAPI contract: its name, its address, its variables replaced by their default value, and its protocol, each none when the contract gives none.</summary>
public sealed record DescribedServer(string Name, string? Address, string? Protocol)
{
    /// <summary>Whether the contract refers to it in another file, or does not hold it: nothing else of it is known.</summary>
    public bool Unresolved { get; init; }

    /// <summary>What the contract says of it, as written; none when it says nothing.</summary>
    public string? Description { get; init; }

    /// <summary>What it asks to be opened; none when the contract says nothing of it.</summary>
    public DescribedAccess? Access { get; init; }
}

/// <summary>
/// The accesses that open a server or an operation, any of them, in the words of <see cref="DescribedOperation.Security"/>
/// (<c>http bearer</c>, <c>apiKey header X-Api-Key</c>, <c>scramSha512</c>): none in the list when it asks for none.
/// </summary>
public sealed record DescribedAccess(IReadOnlyList<string> Security, bool Optional);
