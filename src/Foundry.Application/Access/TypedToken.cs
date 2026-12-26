namespace Foundry.Application.Access;

/// <summary>The name, the team space, the permission and the days of a personal token, as its person typed them.</summary>
public sealed record TypedToken(string? Name, string? Space, string? Permission, int? Days);
