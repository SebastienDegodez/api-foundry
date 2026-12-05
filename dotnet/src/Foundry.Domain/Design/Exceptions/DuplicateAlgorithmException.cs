using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Refusal of two declared algorithms with the same identifier and version: Foundry does not start (PRD §8).</summary>
public sealed class DuplicateAlgorithmException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DuplicateAlgorithm";

    private readonly ConflictingSources sources;

    public DuplicateAlgorithmException(AlgorithmReference algorithm, AlgorithmSource firstSource, AlgorithmSource secondSource)
        : base(Reason)
    {
        Algorithm = algorithm;
        sources = new ConflictingSources(firstSource, secondSource);
    }

    public AlgorithmReference Algorithm { get; }

    public AlgorithmSource FirstSource() => sources.First;

    public AlgorithmSource SecondSource() => sources.Second;
}
