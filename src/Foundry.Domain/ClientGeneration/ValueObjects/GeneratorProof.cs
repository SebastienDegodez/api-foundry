namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The last successful proof of a version of the client generator (FR-404, EP-004-S03): the CI of API Foundry had that
/// Kiota generate the complete client of the reference contract, published it in Native AOT and called it with each of its
/// verified examples against the Microcks mock, every answer received as the example says. The proof of another version than
/// the one pinned proves nothing of it.
/// </summary>
public sealed record GeneratorProof(GeneratorVersion Version, ProofRun Run)
{
    /// <summary>Whether this proof is the one of the version pinned.</summary>
    public bool Proves(PinnedGenerator pinned)
    {
        ArgumentNullException.ThrowIfNull(pinned);
        return Version == pinned.Version;
    }
}
