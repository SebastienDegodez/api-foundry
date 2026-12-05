namespace Foundry.Domain.Contract;

/// <summary>A link to add: its name and description, and what it calls (E3.7).</summary>
public sealed record AddedLink(LinkHeading Heading, LinkCall Call);
