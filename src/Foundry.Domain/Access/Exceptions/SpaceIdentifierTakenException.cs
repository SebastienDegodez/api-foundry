namespace Foundry.Domain.Access;

/// <summary>Refusal: a team space already has this identifier, created here or born from a group, a role, a folder or the settings (A2.2).</summary>
public sealed class SpaceIdentifierTakenException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceIdentifierTaken";
}
