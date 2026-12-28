namespace Foundry.Application.Access;

/// <summary>The identity provider and what it sent of the administrator who reads it (A1.7).</summary>
public sealed record IdentityProviderViewModel(ReceivedProvider Provider, ReceivedPerson Person);
