using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.GenerateScenarios;

/// <summary>
/// Builds the contract of generate-scenarios.feature in business words: « Claims API 0.9 », reading, declaring and closing
/// a claim, each answering the claim. Port of ClaimsContracts.java.
/// </summary>
internal static class ClaimsContracts
{
    internal static readonly ContractDocument Document = new("claims-api-0.9.yaml", "contrat Claims API");

    private static readonly Dictionary<string, OperationKey> Operations = new()
    {
        ["lire un sinistre"] = new OperationKey("GET /claims/{claimId}"),
        ["déclarer un sinistre"] = new OperationKey("POST /claims"),
        ["clore un sinistre"] = new OperationKey("POST /claims/{claimId}/close"),
    };

    private static readonly MediaType Json = new("application/json");

    internal static OperationKey Operation(string businessName) =>
        Operations.TryGetValue(businessName, out var key)
            ? key
            : throw new ArgumentException("Opération inconnue du contrat Claims : " + businessName, nameof(businessName));

    internal static RestContract Claims(IReadOnlyList<string> businessNames)
    {
        var fields = new OrderedDictionary<string, SchemaSpecification> { ["id"] = Text() };
        var claim = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, ["id"]), null)));
        return new RestContract(
            ApiIdentity.Of("Claims API", "0.9"),
            new ContractPaths(
                new ContractOperations([.. businessNames.Select(name => OperationOf(Operation(name), claim))]),
                new UnresolvedReferences([])));
    }

    private static ContractOperation OperationOf(OperationKey key, SchemaSpecification claim)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>();
        if (key.Value.Contains("{claimId}", StringComparison.Ordinal))
        {
            parameters["claimId"] = Text();
        }
        return new ContractOperation(
            key,
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications(
                    [new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(claim, DeclaredExamples.None())))])));
    }

    private static SchemaSpecification Text() =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
}
