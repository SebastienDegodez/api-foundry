namespace Foundry.Application.Access;

/// <summary>What the identity provider sent of the current user, at the sign-in or at the last renewal of their session (A1.7): the provider is not asked again.</summary>
public interface IReceivedIdentity
{
    /// <summary>The provider that gave the identity.</summary>
    ReceivedProvider Provider();

    /// <summary>What it says of the person, as received.</summary>
    ReceivedPerson Person();
}

/// <summary>
/// The provider of an identity: <c>oidc</c> with its issuer, or <c>github</c> with its web address and the organisations whose members may sign
/// in, by name. No address for an identity that names no issuer.
/// </summary>
public sealed record ReceivedProvider(string Kind, string? Address, IReadOnlyList<string> Organisations);

/// <summary>A person as their provider names them, none for what it did not send. Never a token nor a secret.</summary>
public sealed record ReceivedPerson(string? Id, string? Name, string? Email, IReadOnlyList<string> Groups);
