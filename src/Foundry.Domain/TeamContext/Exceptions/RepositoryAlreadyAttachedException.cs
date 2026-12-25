namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: this team space holds this repository already, attached here or bound by the settings of the instance (A2.8).</summary>
public sealed class RepositoryAlreadyAttachedException(SpaceRepository subject) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryAlreadyAttached";

    public SpaceRepository Subject { get; } = subject;
}
