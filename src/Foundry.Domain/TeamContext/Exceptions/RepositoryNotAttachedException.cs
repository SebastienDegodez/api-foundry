namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: no decision attaches this repository to this team space, or another one detached it meanwhile (A2.8).</summary>
public sealed class RepositoryNotAttachedException(SpaceRepository subject) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "RepositoryNotAttached";

    public SpaceRepository Subject { get; } = subject;
}
