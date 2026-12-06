using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TeamMemoryScenarios;

/// <summary>
/// The contract of the team memory scenarios in business words: « API Customers » whose operation « créer un client »
/// receives a customer whose identifier declares no example, so that no rank before the memory gives it. Port of
/// CustomerContracts.java.
/// </summary>
internal static class CustomerContracts
{
    internal static readonly OperationKey CreateCustomer = new("POST /customers");

    internal static ContractDocument Document(RestContract contract) =>
        new(contract.Api.DisplayName() + ".yaml", "contrat " + contract.Api.DisplayName());

    internal static RestContract Customers()
    {
        var customer = new OrderedDictionary<string, SchemaSpecification>
        {
            ["id"] = new(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", null), SchemaMembers.None())),
        };
        var body = new OrderedDictionary<string, SchemaSpecification> { ["customer"] = Object(customer) };
        return new RestContract(ApiIdentity.Of("API Customers", "1.0"),
            new ContractPaths(
                new ContractOperations([new ContractOperation(CreateCustomer,
                    new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), Object(body)),
                        new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)])))]),
                new UnresolvedReferences([])));
    }

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> fields) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields), null)));
}
