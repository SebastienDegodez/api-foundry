using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>Refusal until it is confirmed: these team spaces own this repository, and would share its APIs with the one asked for (A2.8).</summary>
public sealed class RepositoryAttachedElsewhereException(RepositoryName repository, IReadOnlyList<TeamSpaceId> owners) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryAttachedElsewhere";

    public RepositoryName Repository { get; } = repository;

    public IReadOnlyList<TeamSpaceId> Owners { get; } = owners;
}
