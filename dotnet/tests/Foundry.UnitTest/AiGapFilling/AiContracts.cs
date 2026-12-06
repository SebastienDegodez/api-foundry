using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiGapFilling;

/// <summary>
/// The contract of ai-gap-filling.feature in business words: « API Pastry 2.0 » where creating a pastry sends a name its
/// contract declares and a price without example, without maximum and without dictionary. The price is a number from 0.50
/// by steps of 0.50, so that both the AI's 12.50 and the generators' 42.50 of the story's examples are prices the contract
/// accepts; only the missing example and maximum decide the outcome. Port of AiContracts.java.
/// </summary>
public static class AiContracts
{
    public static readonly OperationKey CreatePastry = new("POST /pastry");

    public static OperationKey Operation(string businessName) =>
        businessName == "créer une pâtisserie"
            ? CreatePastry
            : throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName));

    public static ContractDocument Document(RestContract contract) =>
        new(contract.Api.DisplayName() + ".yaml", "contrat " + contract.Api.DisplayName());

    public static RestContract PastryWithAPriceWithoutMaximum()
    {
        var fields = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = new SchemaSpecification(
                new DeclaredValues(new ExampleValue("\"Millefeuille\""), new EnumeratedValues([])),
                new SchemaStructure(new SchemaType("string", null), SchemaMembers.None()),
                SchemaConstraints.None()),
            ["price"] = new SchemaSpecification(
                DeclaredValues.None(),
                new SchemaStructure(new SchemaType("number", null), SchemaMembers.None()),
                new SchemaConstraints(new NumericRange(NumericBound.Inclusive(new BigDecimal("0.50")), null, new BigDecimal("0.50")), (string?)null)),
        };
        var pastry = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, ["name", "price"]), null)));
        return new RestContract(
            ApiIdentity.Of("API Pastry", "2.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        CreatePastry,
                        new OperationSpecification(
                            new RequestSpecification(ParameterSpecifications.None(), pastry),
                            new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)]))),
                ]),
                new UnresolvedReferences([])));
    }
}
