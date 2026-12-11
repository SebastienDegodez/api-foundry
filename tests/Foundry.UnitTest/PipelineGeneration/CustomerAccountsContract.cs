using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>
/// The Customer Accounts 1.0 of the POC microcks-agentic-workflow, cut to the operation the scenario names:
/// <c>GET /customers/by-siren/{siren}</c> names its customer in the path and declares 200 and 400, no 404. Its outline, as
/// the audit reads it, is <c>AuditedContracts.CustomerAccountsOutline</c>. For the bindings of pipeline-generation.feature.
/// </summary>
internal static class CustomerAccountsContract
{
    public const string Name = "Customer Accounts 1.0";

    public static readonly OperationKey BySiren = new("GET /customers/by-siren/{siren}");

    private static readonly MediaType Json = new("application/json");

    public static ContractDocument Document() => new("customer-accounts.yaml", "contrat " + Name);

    public static RestContract RestContract()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["siren"] = new(new DeclaredValues(new ExampleValue("\"552100554\""), EnumeratedValues.None()), new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None())),
        };
        var customer = new DeclaredContent(
            Json,
            new BodySpecification(
                new SchemaSpecification(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None())),
                new DeclaredExamples(new Dictionary<string, ExampleValue> { ["customer"] = new ExampleValue("{\"customerId\":\"C-1042\",\"name\":\"Boulangerie Martin\"}") })));
        return new RestContract(
            ApiIdentity.Of("Customer Accounts", "1.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        BySiren,
                        new OperationSpecification(
                            new RequestSpecification(new ParameterSpecifications(parameters), (SchemaSpecification?)null),
                            new ResponseSpecifications([new ResponseSpecification("200", customer, [customer.MediaType]), new ResponseSpecification("400", null, [])]))),
                ]),
                new UnresolvedReferences([])));
    }
}
