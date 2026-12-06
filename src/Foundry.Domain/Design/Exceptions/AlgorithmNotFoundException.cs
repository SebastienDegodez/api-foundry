using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Refusal of a technique whose algorithm no declaration provides.</summary>
public sealed class AlgorithmNotFoundException(AlgorithmReference algorithm) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "AlgorithmNotFound";

    public AlgorithmReference Algorithm { get; } = algorithm;
}
