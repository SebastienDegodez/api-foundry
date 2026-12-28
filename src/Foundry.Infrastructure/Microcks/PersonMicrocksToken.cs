namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The token the person who asks reads Microcks with (PRD-access A1.5), given by the entry point; none when they have none (a pass
/// Foundry runs by itself, a person signed in without the instance's OpenID Connect provider): the service account reads then.
/// </summary>
internal sealed record PersonMicrocksToken(Func<CancellationToken, Task<string?>> OfTheCaller);
