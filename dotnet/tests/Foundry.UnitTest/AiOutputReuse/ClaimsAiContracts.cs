using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiOutputReuse;

/// <summary>
/// The contract of ai-output-reuse.feature in business words: « Claims API 0.9 » where declaring a claim sends an amount
/// without example nor maximum, and estimating a claim sends a motive without example, so that both are gaps the AI fills.
/// The motive can be limited to a length, the change of contract of AC-03: still a gap, but asked differently. Port of
/// ClaimsAiContracts.java.
/// </summary>
public static class ClaimsAiContracts
{
    public static readonly OperationKey Declare = new("POST /claims");
    public static readonly OperationKey Estimate = new("POST /claims/estimates");

    public static OperationKey Operation(string businessName) =>
        businessName switch
        {
            "déclarer un sinistre" => Declare,
            "estimer un sinistre" => Estimate,
            _ => throw new ArgumentException("Opération inconnue des scénarios : " + businessName, nameof(businessName)),
        };

    public static ContractDocument Document(RestContract contract) => new("claims-api-0.9.yaml", "contrat " + contract.Api.DisplayName());

    /// <summary>The contract, its motive limited to this length when one is given.</summary>
    public static RestContract Claims(int? motiveLength)
    {
        var amount = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(new SchemaType("number", null), SchemaMembers.None()),
            new SchemaConstraints(new NumericRange(NumericBound.Inclusive(new BigDecimal("0.50")), null, new BigDecimal("0.50")), (string?)null));
        var motive = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(new SchemaType("string", null), SchemaMembers.None()),
            new SchemaConstraints(NumericRange.None(), new LengthRange(null, motiveLength), null));
        return new RestContract(
            ApiIdentity.Of("Claims API", "0.9"),
            new ContractPaths(
                new ContractOperations([Sending(Declare, "amount", amount), Sending(Estimate, "motif", motive)]),
                new UnresolvedReferences([])));
    }

    private static ContractOperation Sending(OperationKey operation, string field, SchemaSpecification schema)
    {
        var fields = new OrderedDictionary<string, SchemaSpecification> { [field] = schema };
        var body = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(fields, [field]), null)));
        return new ContractOperation(
            operation,
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), body),
                new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)])));
    }
}
