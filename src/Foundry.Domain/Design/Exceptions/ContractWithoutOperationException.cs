namespace Foundry.Domain.Design;

/// <summary>Refusal of a contract that declares no operation: nothing to design.</summary>
public sealed class ContractWithoutOperationException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractWithoutOperation";
}
