using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of a query or of a modification of a GraphQL API as the last pass kept it: what Foundry could read of it, and its detail, none
/// unless it is read.
/// </summary>
public sealed record GraphQlOperationViewModel(ApiIdentity Api, string Operation, GraphQlReading Reading, GraphQlOperationDetailViewModel? Detail)
{
    /// <summary>The address of the operation in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>Its examples and what its mock answers; none when the last pass kept nothing of them.</summary>
    public GraphQlMockViewModel? Mock { get; init; }

    /// <summary>The same page with this mock: the call written from the schema keeps its command unless the mock has nothing to answer.</summary>
    internal GraphQlOperationViewModel With(GraphQlMockViewModel? mock) => this with
    {
        Mock = mock,
        Detail = Detail is { Call: { } call } && mock?.Answers() is false ? Detail with { Call = call with { Curl = null } } : Detail,
    };

    internal static GraphQlOperationViewModel Of(ApiIdentity api, string key, CatalogueGraphQl? kept, MockAddress? mock)
    {
        if (GraphQlReadings.Of(kept) is not GraphQlReading.Read and var unread)
        {
            return new(api, key, unread, null);
        }

        var schema = kept!.ToSchema();
        if (schema.Named(key) is not { } operation)
        {
            return new(api, key, GraphQlReading.Undescribed, null);
        }

        var exchange = GraphQlExchange.Of(schema.Types, operation);
        return exchange.FitsAPage(schema.Types)
            ? new(api, key, GraphQlReading.Read, GraphQlOperationDetailViewModel.Of(schema.Types, operation, exchange, mock))
            : new(api, key, GraphQlReading.TooLarge, null);
    }
}

/// <summary>
/// What an operation of a GraphQL API is: what its schema says of it, what it gives, its arguments and the fields of their types, the input
/// types these name without opening them, the types to choose among to read the answer, and the call to copy, none when an example of its
/// variables would be too large.
/// </summary>
public sealed record GraphQlOperationDetailViewModel(
    GraphQlFieldViewModel Result, GraphQlFieldsViewModel Arguments, GraphQlTypesViewModel Inputs, GraphQlTypesViewModel Types, GraphQlCallViewModel? Call)
{
    internal static GraphQlOperationDetailViewModel Of(GraphQlTypes types, GraphQlOperation operation, GraphQlExchange exchange, MockAddress? mock) => new(
        GraphQlFieldViewModel.Of(types, new GraphQlRow(GraphQlTrail.From(null), operation.Field)),
        GraphQlFieldsViewModel.Of(types, exchange.Sent.Arguments),
        GraphQlTypesViewModel.Of(types, exchange.Sent.Beside),
        GraphQlTypesViewModel.Of(types, exchange.Received),
        GraphQlCall.Of(types, operation) is { } call ? new GraphQlCallViewModel(call.Query, call.Variables(), mock is null ? null : call.CurlTo(mock)) : null);
}

/// <summary>The call of an operation: its query, the example of its variables as JSON, and the same as a command, none when Foundry knows no address of Microcks.</summary>
public sealed record GraphQlCallViewModel(string Query, string Variables, string? Curl);

/// <summary>The types a person chooses among, and how many Foundry left out.</summary>
public sealed record GraphQlTypesViewModel(IReadOnlyList<GraphQlTypeViewModel> Choices, int LeftOut)
{
    internal static GraphQlTypesViewModel Of(GraphQlTypes types, GraphQlTypeReadings readings) =>
        new([.. readings.Types.Select(reading => new GraphQlTypeViewModel(reading.Type.Name(), reading.Type.Description(), GraphQlFieldsViewModel.Of(types, reading.Rows)))], readings.LeftOut);
}

/// <summary>A type by its name, what the schema says of it, none when it says nothing, and its fields.</summary>
public sealed record GraphQlTypeViewModel(string Name, string? Description, GraphQlFieldsViewModel Fields);

/// <summary>The fields of a type or the arguments of an operation, those of their own types opened in place (<c>director.name</c>), and how many Foundry left out.</summary>
public sealed record GraphQlFieldsViewModel(IReadOnlyList<GraphQlFieldViewModel> Shown, int LeftOut)
{
    internal static GraphQlFieldsViewModel Of(GraphQlTypes types, GraphQlRows rows) => new([.. rows.Shown.Select(row => GraphQlFieldViewModel.Of(types, row))], rows.LeftOut);
}

/// <summary>
/// A field or an argument: its name, its type as the schema writes it (<c>[Film!]!</c>), whether it may be null, what the schema says of
/// it, why it is deprecated, empty without a reason and none unless it is, its default value, the arguments it takes itself, and what its type
/// stands for: the values of an enumeration, or the types of a union or of an interface.
/// </summary>
public sealed record GraphQlFieldViewModel(string Name, string Type, bool Nullable)
{
    public string? Description { get; init; }

    public string? Deprecation { get; init; }

    public string? Default { get; init; }

    /// <summary>Each as the schema writes it (<c>first: Int = 10</c>).</summary>
    public IReadOnlyList<string> Arguments { get; init; } = [];

    /// <summary>What the schema says of its type, shortened, when that is a value the schema declares: an enumeration or a scalar.</summary>
    public string? TypeDescription { get; init; }

    public IReadOnlyList<GraphQlValueViewModel> Values { get; init; } = [];

    public IReadOnlyList<string> OneOf { get; init; } = [];

    internal static GraphQlFieldViewModel Of(GraphQlTypes types, GraphQlRow row)
    {
        var (field, meaning) = (row.Field, row.Field.Meaning());
        var type = types.Of(field);
        return new GraphQlFieldViewModel(row.Name(), field.Type().Value, !field.Type().IsRequired())
        {
            Description = meaning.Words.Description,
            Deprecation = meaning.Words.Deprecation,
            Default = meaning.Default,
            Arguments = [.. field.Arguments().Select(argument => argument.Written())],
            TypeDescription = type?.ValueSummary(),
            Values = type?.Kind() == GraphQlKind.Enum ? [.. type.Names().Select(name => new GraphQlValueViewModel(name.Value, name.Words.Summary(), name.Words.IsDeprecated()))] : [],
            OneOf = type?.IsOneOfSeveral() is true ? [.. type.Names().Select(name => name.Value)] : [],
        };
    }
}

/// <summary>A value of an enumeration, what the schema says of it, shortened, none when it says nothing, and whether it is deprecated.</summary>
public sealed record GraphQlValueViewModel(string Value, string? Description, bool Deprecated);
