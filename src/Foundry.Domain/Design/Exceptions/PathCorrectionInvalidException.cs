namespace Foundry.Domain.Design;

/// <summary>
/// Refusal of a correction that does not keep the shape of the proposed pattern, or that names a parameter generically
/// (<c>{param1}</c>) (E2.8, E2.12). Names both patterns.
/// </summary>
public sealed class PathCorrectionInvalidException(string proposed, string corrected) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PathCorrectionInvalid";

    public string Proposed { get; } = proposed;

    public string Corrected { get; } = corrected;
}
