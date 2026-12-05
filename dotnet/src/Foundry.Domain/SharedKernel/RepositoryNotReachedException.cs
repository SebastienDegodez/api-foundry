namespace Foundry.Domain.SharedKernel;

/// <summary>
/// Refusal of a repository a team space cannot reach (E5.6, §11 Isolation): one outside the repositories an
/// administrator bound to the team space, or one Foundry's identity on its forge does not reach. Both answer the same,
/// so the answer never tells whether another team's repository exists.
/// </summary>
public sealed class RepositoryNotReachedException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryNotReached";

    public RepositoryName Repository { get; } = repository;
}
