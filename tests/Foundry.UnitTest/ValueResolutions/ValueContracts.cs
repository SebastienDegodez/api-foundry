using System.Globalization;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ValueResolutions;

/// <summary>
/// Builds the contracts of value-resolution.feature in business words: « API Pastry 2.0 » with its pastry of five fields,
/// « Order API 1.3 » with a customer email and a payment IBAN. Only the values the steps name decide an outcome; the others
/// (a description, the sizes, the statuses) only give each field a contract value. Port of ValueContracts.java.
/// </summary>
internal static class ValueContracts
{
    internal static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    internal static readonly OperationKey UpdatePastry = new("PATCH /pastry/{name}");
    internal static readonly OperationKey CreateOrder = new("POST /orders");
    internal static readonly IReadOnlyList<string> PastryFields = ["name", "price", "description", "size", "status"];

    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lire une pâtisserie"] = ReadPastry,
        ["modifier une pâtisserie"] = UpdatePastry,
        ["créer une commande"] = CreateOrder,
    };

    private static readonly MediaType Json = new("application/json");

    internal static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    internal static ContractDocument Document(RestContract contract) =>
        new(contract.Api.DisplayName() + ".yaml", "contrat " + contract.Api.DisplayName());

    /// <summary>
    /// API Pastry 2.0: reading and changing a pastry whose price declares the example and range a step names, and whose
    /// object requires these fields.
    /// </summary>
    internal static RestContract Pastry(string priceExample, string minimum, string maximum, IReadOnlyList<string> required)
    {
        var fields = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Scalar("string", null, "\"Millefeuille\"", [], SchemaConstraints.None()),
            ["price"] = Scalar(
                "number",
                null,
                priceExample,
                [],
                new SchemaConstraints(
                    new NumericRange(NumericBound.Inclusive(decimal.Parse(minimum, NumberStyles.Float, CultureInfo.InvariantCulture)), NumericBound.Inclusive(decimal.Parse(maximum, NumberStyles.Float, CultureInfo.InvariantCulture)), null),
                    (string?)null)),
            ["description"] = Scalar("string", null, "\"Pâte feuilletée et crème pâtissière\"", [], SchemaConstraints.None()),
            ["size"] = Scalar("string", null, null, ["\"S\"", "\"M\"", "\"L\""], SchemaConstraints.None()),
            ["status"] = Scalar("string", null, null, ["\"AVAILABLE\"", "\"SOLD_OUT\""], SchemaConstraints.None()),
        };
        var pastry = Object(fields, required);
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Scalar("string", null, "\"Millefeuille\"", [], SchemaConstraints.None()),
        };
        return Contract(
            "API Pastry",
            "2.0",
            new ContractOperation(ReadPastry, new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null), Ok(pastry))),
            new ContractOperation(UpdatePastry, new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), pastry), Ok(pastry))));
    }

    /// <summary>Order API 1.3: creating an order whose customer email (format email) and payment IBAN declare no example.</summary>
    internal static RestContract Order()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification> { ["email"] = Scalar("string", "email", null, [], SchemaConstraints.None()) };
        var payment = new OrderedDictionary<string, SchemaSpecification> { ["iban"] = Scalar("string", null, null, [], SchemaConstraints.None()) };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["customer"] = Object(customer, []),
            ["payment"] = Object(payment, []),
        };
        return Contract(
            "Order API",
            "1.3",
            new ContractOperation(
                CreateOrder,
                new OperationSpecification(
                    new RequestSpecification(ParameterSpecifications.None(), Object(order, [])),
                    new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)]))));
    }

    private static RestContract Contract(string name, string version, params ContractOperation[] operations) =>
        new(ApiIdentity.Of(name, version), new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])));

    private static ResponseSpecifications Ok(SchemaSpecification body) =>
        new([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))]);

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> fields, IReadOnlyList<string> required) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, required), null)));

    private static SchemaSpecification Scalar(string type, string? format, string? example, IReadOnlyList<string> enumeration, SchemaConstraints constraints) =>
        new(
            new DeclaredValues(example is null ? null : new ExampleValue(example), new EnumeratedValues(enumeration.Select(value => new ExampleValue(value)))),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.None()),
            constraints);
}
