using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.DeclaredErrors;

/// <summary>
/// Builds the one-operation contracts the scenarios of declared-errors.feature name, in business words. The operation
/// declares its success response; the scenario adds what it decides: a « non trouvée » response, a required field in a
/// format with a validation error response, or no error response at all. The values the scenarios do not decide are those
/// of the reference contracts (API Pastry 2.0, Order API 1.3, Payment API 2.1). Port of DeclaredErrorsContracts.java.
/// </summary>
internal static class DeclaredErrorsContracts
{
    internal const string NotFound = "404";
    internal const string ValidationError = "400";

    private static readonly MediaType Json = new("application/json");
    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lire une pâtisserie"] = new OperationKey("GET /pastry/{name}"),
        ["créer une commande"] = new OperationKey("POST /orders"),
        ["supprimer un paiement"] = new OperationKey("DELETE /payments/{paymentId}"),
    };

    private static readonly Dictionary<string, string> PathParameterValues = new()
    {
        ["lire une pâtisserie"] = "\"Millefeuille\"",
        ["supprimer un paiement"] = "\"PAY-2026-0042\"",
    };

    private static readonly Dictionary<string, string> SuccessStatus = new()
    {
        ["GET"] = "200",
        ["POST"] = "201",
        ["DELETE"] = "204",
    };

    internal static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    internal static ContractDocument Document(string contractName) => new(contractName + ".yaml", "contrat " + contractName);

    /// <summary>The value the contract declares for the path parameter of an operation.</summary>
    internal static string? DeclaredPathValue(string businessName) => PathParameterValues.GetValueOrDefault(businessName);

    /// <summary>An operation declaring its success response and a « non trouvée » one.</summary>
    internal static RestContract WithNotFound(string contractName, string businessName) =>
        Contract(contractName, businessName, null, [new ResponseSpecification(NotFound, (DeclaredContent?)null)]);

    /// <summary>
    /// An operation whose request body requires the field at <paramref name="fieldPath"/> in <paramref name="format"/>,
    /// declaring a validation error response.
    /// </summary>
    internal static RestContract WithRequiredFormattedField(string contractName, string businessName, string fieldPath, string format)
    {
        var names = fieldPath.Split('.');
        var field = new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", format), SchemaMembers.None()));
        for (var depth = names.Length - 1; depth >= 0; depth--)
        {
            var properties = new OrderedDictionary<string, SchemaSpecification> { [names[depth]] = field };
            field = new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, [names[depth]]), null)));
        }
        var body = new SchemaSpecification(
            new DeclaredValues(new ExampleValue(Nested(names, "\"lea.durand@example.com\"")), EnumeratedValues.None()),
            field.Structure);
        var problem = new ResponseSpecification(
            ValidationError,
            new DeclaredContent(Json, new BodySpecification(Object(), Declared("{\"title\":\"Invalid order\",\"status\":400}"))));
        return Contract(contractName, businessName, body, [problem]);
    }

    /// <summary>An operation declaring its success response only.</summary>
    internal static RestContract WithoutErrorResponse(string contractName, string businessName) =>
        Contract(contractName, businessName, null, []);

    private static RestContract Contract(string contractName, string businessName, SchemaSpecification? body, IReadOnlyList<ResponseSpecification> errorResponses)
    {
        var key = Operation(businessName);
        var verb = key.Value[..key.Value.IndexOf(' ', StringComparison.Ordinal)];
        var parameters = new OrderedDictionary<string, SchemaSpecification>();
        if (PathParameterValues.TryGetValue(businessName, out var value))
        {
            var start = key.Value.IndexOf('{', StringComparison.Ordinal) + 1;
            var end = key.Value.IndexOf('}', StringComparison.Ordinal);
            parameters[key.Value[start..end]] = new SchemaSpecification(
                new DeclaredValues(new ExampleValue(value), EnumeratedValues.None()),
                new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        }
        var success = SuccessStatus[verb];
        var responses = new List<ResponseSpecification>
        {
            new(success, success == "204" ? null : new DeclaredContent(Json, new BodySpecification(Object(), Declared("{}")))),
        };
        responses.AddRange(errorResponses);
        var lastSpace = contractName.LastIndexOf(' ');
        return new RestContract(
            ApiIdentity.Of(contractName[..lastSpace], contractName[(lastSpace + 1)..]),
            new ContractPaths(
                new ContractOperations(
                    [new ContractOperation(key, new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), body), new ResponseSpecifications(responses)))]),
                new UnresolvedReferences([])));
    }

    private static string Nested(string[] names, string leaf)
    {
        var json = leaf;
        for (var depth = names.Length - 1; depth >= 0; depth--)
        {
            json = "{\"" + names[depth] + "\":" + json + "}";
        }
        return json;
    }

    private static SchemaSpecification Object() =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));

    private static DeclaredExamples Declared(string json) =>
        new(new Dictionary<string, ExampleValue> { ["example"] = new ExampleValue(json) });
}
