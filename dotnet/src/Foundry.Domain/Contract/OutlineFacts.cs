namespace Foundry.Domain.Contract;

/// <summary>What a contract writes besides its operations: its terms and its marks (E1.9, E1.18).</summary>
public sealed record OutlineFacts(ContractTerms Terms, ContractMarks Marks);
