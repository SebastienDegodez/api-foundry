using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Refusal of a contract that declares the same operation key twice.</summary>
public sealed class DuplicateOperationException(OperationKey operation) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DuplicateOperation";

    public OperationKey Operation { get; } = operation;
}
