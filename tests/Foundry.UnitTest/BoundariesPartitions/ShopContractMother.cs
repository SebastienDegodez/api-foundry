using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.BoundariesPartitions;

/// <summary>
/// Builds the contract of the scenarios, in business words: one operation that declares a success response and an error
/// response, and whose request body holds the one field the scenario names, with the constraint it names. The API
/// (« Shop API 1.0 »), the operation (<c>POST /orders</c>) and the media type decide no outcome the scenarios assert. Port of
/// ShopContractMother.java.
/// </summary>
internal static class ShopContractMother
{
    internal static readonly OperationKey Operation = new("POST /orders");
    internal static readonly ContractDocument Document = new("shop-api-1.0.yaml", "contrat Shop API 1.0");

    private static readonly SchemaSpecification Object = new(
        DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));

    /// <summary>A number field declared between two inclusive bounds.</summary>
    internal static SchemaSpecification NumberBetween(string minimum, string maximum) =>
        Schemas.Bounded("number", Schemas.Inclusive(minimum), Schemas.Inclusive(maximum));

    /// <summary>A string field limited to the listed values.</summary>
    internal static SchemaSpecification StringAmong(params string[] values) =>
        new(
            new DeclaredValues(null, new EnumeratedValues(values.Select(value => new ExampleValue("\"" + value + "\"")))),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));

    /// <summary>An integer field without minimum or maximum.</summary>
    internal static SchemaSpecification UnboundedInteger() =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("integer"), SchemaMembers.None()));

    /// <summary>The contract: one operation whose body holds the one field, declaring the success and the error statuses given.</summary>
    internal static RestContract WithField(string field, SchemaSpecification schema, string successStatus, string errorStatus)
    {
        var properties = new OrderedDictionary<string, SchemaSpecification> { [field] = schema };
        var body = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, [field]), null)));
        var operation = new ContractOperation(
            Operation,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification>()), body),
                new ResponseSpecifications([Response(successStatus), Response(errorStatus)])));
        return new RestContract(
            ApiIdentity.Of("Shop API", "1.0"),
            new ContractPaths(new ContractOperations([operation]), new UnresolvedReferences([])));
    }

    private static ResponseSpecification Response(string status) =>
        new(status, new DeclaredContent(new MediaType("application/json"), new BodySpecification(Object, DeclaredExamples.None())));
}
