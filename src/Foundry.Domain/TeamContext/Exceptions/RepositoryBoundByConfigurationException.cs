namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: the settings of the instance bind this repository to this team space, and they alone take it off (A2.8).</summary>
public sealed class RepositoryBoundByConfigurationException(SpaceRepository subject) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryBoundByConfiguration";

    public SpaceRepository Subject { get; } = subject;
}
