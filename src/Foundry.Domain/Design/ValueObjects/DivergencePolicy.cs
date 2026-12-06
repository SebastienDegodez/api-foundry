namespace Foundry.Domain.Design;

/// <summary>How a team treats each rule (E2.6) and updates its contracts (E2.13).</summary>
public sealed record DivergencePolicy(RuleTreatments Treatments, ContractUpdateMode Update)
{
    public static DivergencePolicy Standard() => new(RuleTreatments.Standard(), ContractUpdateMode.DocumentedOnly);
}
