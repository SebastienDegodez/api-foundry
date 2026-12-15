namespace Foundry.Domain.Design;

/// <summary>
/// The header a secured operation requires its credential in: <c>Authorization</c> for an HTTP, OAuth 2 or OpenID Connect
/// scheme, the name of an API key sent in a header. A request without it reaches the operation's 401 (#626).
/// </summary>
public sealed record RequiredCredential(string Header);
