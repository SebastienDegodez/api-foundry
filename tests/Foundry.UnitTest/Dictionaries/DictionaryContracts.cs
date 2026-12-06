using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Dictionaries;

/// <summary>
/// Builds the contracts of dictionaries.feature in business words: « API Pastry 2.0 » whose pastry name declares no
/// example, « Order API 1.3 » whose customer postal code declares none and which has no VAT number. Only the fields the
/// steps name decide an outcome; the price and the email are there to make the contract realistic and take their value from
/// another rank. Port of DictionaryContracts.java.
/// </summary>
internal static class DictionaryContracts
{
    internal static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    internal static readonly OperationKey CreateOrder = new("POST /orders");

    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lire une pâtisserie"] = ReadPastry,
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
    /// API Pastry 2.0: reading a pastry whose name declares no example, in its path as in its response (which reuses the
    /// name the request gives), and whose price declares 4.4.
    /// </summary>
    internal static RestContract PastryWithoutNameExample()
    {
        var fields = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = Scalar("string", null, null),
            ["price"] = Scalar("number", null, "4.4"),
        };
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Scalar("string", null, null) };
        return Contract(
            "API Pastry",
            "2.0",
            new ContractOperation(
                ReadPastry,
                new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null), Ok(Object(fields)))));
    }

    /// <summary>
    /// Order API 1.3: creating an order whose customer has an email and a postal code without example, and whose payment has
    /// an IBAN; no field is named vatNumber.
    /// </summary>
    internal static RestContract Order()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification>
        {
            ["email"] = Scalar("string", "email", null),
            ["postalCode"] = Scalar("string", null, null),
        };
        var payment = new OrderedDictionary<string, SchemaSpecification> { ["iban"] = Scalar("string", null, null) };
        var order = new OrderedDictionary<string, SchemaSpecification>
        {
            ["customer"] = Object(customer),
            ["payment"] = Object(payment),
        };
        return Contract(
            "Order API",
            "1.3",
            new ContractOperation(
                CreateOrder,
                new OperationSpecification(
                    new RequestSpecification(ParameterSpecifications.None(), Object(order)),
                    new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)]))));
    }

    private static RestContract Contract(string name, string version, params ContractOperation[] operations) =>
        new(ApiIdentity.Of(name, version), new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])));

    private static ResponseSpecifications Ok(SchemaSpecification body) =>
        new([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(body, DeclaredExamples.None())))]);

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> fields) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields), null)));

    private static SchemaSpecification Scalar(string type, string? format, string? example) =>
        new(
            new DeclaredValues(example is null ? null : new ExampleValue(example), EnumeratedValues.None()),
            new SchemaStructure(new SchemaType(type, format), SchemaMembers.None()));
}
