namespace Foundry.Domain.Proposal;

/// <summary>
/// The person who decides on an item, as the entry point knows them: the name of the signed-in user, never blank
/// (E1.13).
/// </summary>
public sealed record Reviewer(string Name)
{
    public static readonly Reviewer TeamRule = new("team rule");

    // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
    public string Name { get; } = string.IsNullOrWhiteSpace(Name)
        ? throw new ArgumentException("A reviewer has a name", nameof(Name))
        : Name;
}
