using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TeamSkillsScenarios;

/// <summary>
/// The contract of team-skills.feature in business words: « API Order » where creating a contract sends a
/// <c>contractNumber</c> and a <c>paymentReference</c>, two texts without example, format, pattern or dictionary: gaps that
/// no rank of PRD §9 before the AI fills, so that only the skills decide their shape. Port of OrderContracts.java.
/// </summary>
internal static class OrderContracts
{
    public static readonly OperationKey CreateContract = new("POST /contracts");

    public static OperationKey Operation(string businessName) =>
        businessName == "créer un contrat"
            ? CreateContract
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    public static ContractDocument Document(RestContract contract) =>
        new(contract.Api.DisplayName() + ".yaml", "contrat " + contract.Api.DisplayName());

    public static RestContract OrderWithTwoTextsWithoutExample(string first, string second)
    {
        var fields = new OrderedDictionary<string, SchemaSpecification> { [first] = Text(), [second] = Text() };
        var contract = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, [first, second]), null)));
        return new RestContract(
            ApiIdentity.Of("API Order", "1.3"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        CreateContract,
                        new OperationSpecification(
                            new RequestSpecification(ParameterSpecifications.None(), contract),
                            new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)]))),
                ]),
                new UnresolvedReferences([])));
    }

    private static SchemaSpecification Text() =>
        new(DeclaredValues.None(), new SchemaStructure(new SchemaType("string", null), SchemaMembers.None()), SchemaConstraints.None());
}
