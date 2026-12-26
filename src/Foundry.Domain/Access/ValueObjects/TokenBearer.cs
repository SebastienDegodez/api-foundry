namespace Foundry.Domain.Access;

/// <summary>Who calls with a personal token: the person as they were last read, and what the token limits them to.</summary>
public sealed record TokenBearer(IdentifiedPerson Person, TokenScope Scope);
