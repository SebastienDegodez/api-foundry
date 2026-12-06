namespace Foundry.Domain.Contract;

/// <summary>The references and the names a contract writes (E1.9).</summary>
public sealed record ContractTerms(ContractReferences References, PropertyNames Names);
