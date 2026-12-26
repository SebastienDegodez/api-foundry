namespace Foundry.Domain.Access;

/// <summary>
/// The SHA-256 of a personal token, all Foundry keeps of it (A6.3). A token holds 256 random bits: nobody finds it back from its
/// fingerprint, nor tries every one, so that neither a salt nor a slow function would add anything.
/// </summary>
public sealed record TokenFingerprint(string Value);
