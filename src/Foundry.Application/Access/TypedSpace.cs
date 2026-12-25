namespace Foundry.Application.Access;

/// <summary>
/// The identifier and the name of a team space as an administrator typed them, read once their right is checked: anyone else is
/// refused the same way whatever they typed.
/// </summary>
public sealed record TypedSpace(string? Identifier, string? Name);
