namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The operations a contract text describes (FR-103), published by Contract governance as plain records: no type of its
/// domain crosses them.
/// </summary>
public sealed record ContractDescription(IReadOnlyList<DescribedOperation> Operations)
{
    /// <summary>What the contract says of the API (<c>info.description</c>), as written; none when it gives none (EP-001-S18).</summary>
    public string? Description { get; init; }

    /// <summary>The licence it gives the API (<c>info.license</c>), as written; none when it gives none (EP-006-S10).</summary>
    public DescribedLicense? License { get; init; }
}

/// <summary>The licence of a contract as written, not checked: its name, and the address of its terms, each none when it gives none.</summary>
public sealed record DescribedLicense(string? Name, string? Url);

/// <summary>
/// An operation of a contract: its verb and path (<c>POST /refunds</c>), its <c>operationId</c> and its group, its first
/// tag, none when the contract gives none; and the fields of its request.
/// </summary>
public sealed record DescribedOperation(string Key, string? Id, string? Group, IReadOnlyList<DescribedField> Fields)
{
    /// <summary>How a page names the operation: its <c>operationId</c>, else its verb and path.</summary>
    public string Name => Id ?? Key;

    /// <summary>What the contract says of the operation (its <c>description</c>, else its <c>summary</c>), as written; none when it gives none (EP-001-S18).</summary>
    public string? Description { get; init; }

    /// <summary>The statuses of the responses it declares, as written, in the order of the contract (FR-503).</summary>
    public required IReadOnlyList<string> Responses { get; init; }

    /// <summary>
    /// The accesses that open the operation, any of them, as its <c>security</c>, or that of the contract, names them (FR-502): a
    /// scheme by its type and what tells it apart (<c>http bearer</c>, <c>apiKey header X-Api-Key</c>, <c>oauth2</c>), several asked
    /// for at once joined by <c> + </c>; none when it asks for none.
    /// </summary>
    public IReadOnlyList<string> Security { get; init; } = [];

    /// <summary>Whether the operation also opens without any of these accesses: its <c>security</c> lists one that asks for nothing.</summary>
    public bool SecurityOptional { get; init; }

    /// <summary>What each response it declares carries, in the order of the contract; the fields of each are among <see cref="ResponseFields"/>.</summary>
    public IReadOnlyList<DescribedAnswer> Answers { get; init; } = [];

    /// <summary>
    /// The fields of its responses, each at the place <c>response 200</c> of its status (FR-602), one of the items of a response that
    /// is an array named <c>[].id</c>; none for a response that declares none, or once those of the whole contract are beyond the
    /// bound of a description.
    /// </summary>
    public IReadOnlyList<DescribedField> ResponseFields { get; init; } = [];
}

/// <summary>
/// A response of an operation: its status as written (<c>201</c>, <c>4XX</c>, <c>default</c>) and the type of its content, that of
/// its first media type; no type for a response declared without content.
/// </summary>
public sealed record DescribedAnswer(string Status, DescribedType? Type)
{
    /// <summary>What the contract says of the response, as written; none when it gives none.</summary>
    public string? Description { get; init; }

    /// <summary>Whether its content could be read: not when it is in another file, nested too deep, or beyond the bound of a description.</summary>
    public bool Readable { get; init; } = true;
}

/// <summary>
/// A field of an operation, of its request or of a response: its name (<c>billing.city</c> for a property of a property, <c>lines[].sku</c>
/// for one of the items of an array), where it is sent (<c>path</c>, <c>query</c>, <c>header</c> or <c>body</c>), or the
/// response that carries it (<c>response 200</c>), its type, whether it is required, and the rules the contract gives it.
/// </summary>
public sealed record DescribedField(string Name, string Place, DescribedType Type, bool Required, DescribedRules Rules)
{
    /// <summary>What else the contract says of it; none when it says nothing.</summary>
    public DescribedMeaning? Meaning { get; init; }
}

/// <summary>
/// What a contract says of a field to whoever fills or reads it, each as written and none when it says nothing: its description, its
/// default value and its example, a list or an object as compact JSON, and whether it is deprecated.
/// </summary>
public sealed record DescribedMeaning
{
    /// <summary>The contract says nothing.</summary>
    public static DescribedMeaning None { get; } = new();

    public string? Description { get; init; }

    public string? Default { get; init; }

    public string? Example { get; init; }

    public bool Deprecated { get; init; }
}

/// <summary>
/// The type of a field as the contract declares it: its kind (<c>string</c>, <c>integer</c>, <c>number</c>, <c>boolean</c>,
/// <c>array</c>, <c>object</c>; none when the contract gives none), the kind of its items for an array, its format and its
/// unit (<c>x-unit</c>), each none when the contract gives none.
/// </summary>
public sealed record DescribedType(string? Kind, string? Items, string? Format, string? Unit)
{
    /// <summary>
    /// Whether the contract combines schemas or types to give it (<c>allOf</c>, <c>anyOf</c>, <c>oneOf</c>, several types
    /// but <c>null</c>): the kind and the format are then what a reader understands, not one type a generator is sure to take.
    /// </summary>
    public bool Combined { get; init; }
}

/// <summary>
/// The rules the contract gives a field, each none when it gives none: its values (<c>enum</c>), its bounds as the contract
/// writes them (<c>minimum</c>, <c>maximum</c>, each exclusive or not), its lengths, its pattern, the number of its items.
/// </summary>
public sealed record DescribedRules(
    IReadOnlyList<string> Values,
    DescribedBound? Minimum,
    DescribedBound? Maximum,
    int? MinLength,
    int? MaxLength,
    string? Pattern,
    int? MinItems,
    int? MaxItems);

/// <summary>A bound of a number as the contract writes it (<c>99999999</c>, <c>0.01</c>), and whether it is exclusive.</summary>
public sealed record DescribedBound(string Value, bool Exclusive);
