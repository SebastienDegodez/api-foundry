namespace Foundry.Domain.Contract;

/// <summary>
/// The name of a link under its response's <c>links</c> (<c>getOrder</c>) and its description, which says where Foundry
/// deduced it from.
/// </summary>
public sealed record LinkHeading(string Name, string Description);
