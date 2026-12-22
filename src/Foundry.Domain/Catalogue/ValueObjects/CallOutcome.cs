namespace Foundry.Domain.Catalogue;

/// <summary>What the answer to a call is for the contract of the operation (FR-503).</summary>
public enum CallOutcome
{
    /// <summary>An answer the contract declares, under 400.</summary>
    Success,

    /// <summary>An error, 400 or over, the contract declares.</summary>
    DeclaredError,

    /// <summary>An answer the contract does not declare, whatever its status.</summary>
    Undeclared,
}
