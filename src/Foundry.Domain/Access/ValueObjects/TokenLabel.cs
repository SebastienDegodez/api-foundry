namespace Foundry.Domain.Access;

/// <summary>Whose personal token it is, and the name they gave it.</summary>
public sealed record TokenLabel(PersonId Person, TokenName Name);
