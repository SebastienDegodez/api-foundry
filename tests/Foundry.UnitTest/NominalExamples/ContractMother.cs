using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// Builds the contracts the scenarios name, in business words: a contract « API Pastry 2.0 » and its operations « lire une
/// pâtisserie »… Each operation declares one success response with an object schema; no value of it decides an outcome the
/// scenarios assert. Port of ContractMother.java.
/// </summary>
internal static class ContractMother
{
    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lister les pâtisseries"] = new OperationKey("GET /pastry"),
        ["lire une pâtisserie"] = new OperationKey("GET /pastry/{name}"),
        ["modifier une pâtisserie"] = new OperationKey("PATCH /pastry/{name}"),
        ["créer une commande"] = new OperationKey("POST /orders"),
        ["lire une commande"] = new OperationKey("GET /orders/{id}"),
    };

    private static readonly SchemaSpecification ObjectSchema = new(
        DeclaredValues.None(),
        new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));

    public static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    public static ContractDocument Document(string contractName) => new(contractName + ".yaml", "contrat " + contractName);

    public static RestContract RestContract(string contractName, IReadOnlyList<OperationKey> operations)
    {
        var lastSpace = contractName.LastIndexOf(' ');
        var apiName = contractName[..lastSpace];
        var apiVersion = contractName[(lastSpace + 1)..];
        var contractOperations = operations.Select(key => new ContractOperation(
            key,
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), (SchemaSpecification?)null),
                new ResponseSpecifications([new ResponseSpecification("200", new DeclaredContent(new MediaType("application/json"), new BodySpecification(ObjectSchema, DeclaredExamples.None())))]))));
        return new RestContract(
            ApiIdentity.Of(apiName, apiVersion),
            new ContractPaths(new ContractOperations([.. contractOperations]), new UnresolvedReferences([])));
    }
}
