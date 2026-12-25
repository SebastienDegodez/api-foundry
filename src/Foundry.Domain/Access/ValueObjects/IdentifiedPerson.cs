namespace Foundry.Domain.Access;

/// <summary>A person and what their identity provider says of them.</summary>
public sealed record IdentifiedPerson(PersonId Id, PersonStanding Standing);
