using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What the contract kept beside an operation says of the types of its request (FR-304): each value of an example is given
/// its declared type; none when the operation is not described, and every value stays as it is.
/// </summary>
internal sealed record DescribedRequest(IReadOnlyList<CatalogueOperation> Operations)
{
    private const string PathPlace = "path";
    private const string QueryPlace = "query";
    private const string BodyPlace = "body";

    internal static DescribedRequest Of(string operation, CatalogueOperationDescription? described) =>
        new([.. (described?.Operations ?? []).Where(candidate => candidate.Key == operation)]);

    /// <summary>The parameters of the path, but those whose type is combined: Kiota gives them a text.</summary>
    internal ValueList<PathParameter> PathParameters() =>
        [.. Operations.SelectMany(operation => TypedParameters(operation, PathPlace)).Select(field => PathParameter.Typed(field.Name, field.Type.Kind, field.Type.Format))];

    /// <summary>The value of this query parameter, of its declared type; as it is when that type is combined: Kiota may give it a text.</summary>
    internal CallValue QueryValue(string name, CallValue value) => Applied(operation => TypedParameters(operation, QueryPlace), name, value);

    /// <summary>The value of the member of the body the contract names so (<c>customer.id</c>, <c>lines[].sku</c>), of its declared type, which Kiota gives it even when it is combined.</summary>
    internal CallValue BodyValue(string name, CallValue value) => Applied(operation => operation.Fields.Where(field => field.Place == BodyPlace), name, value);

    private static IEnumerable<CatalogueField> TypedParameters(CatalogueOperation operation, string place) =>
        operation.Fields.Where(field => field.Place == place && operation.CombinedParameters?.Contains(field.Name) != true);

    private CallValue Applied(Func<CatalogueOperation, IEnumerable<CatalogueField>> fields, string name, CallValue value) =>
        Operations.SelectMany(fields).FirstOrDefault(field => field.Name == name) is { } field
            ? new DeclaredType(field.Type.Kind, field.Type.Format).Applied(value)
            : value;
}
