namespace Foundry.Domain.Contract;

/// <summary>What the security rules read of an operation (E1.18).</summary>
public enum OperationTrait
{
    Unsecured,
    Public,
    NumericIdentifier,
    ChangesState,
}
