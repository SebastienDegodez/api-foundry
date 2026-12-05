using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The person who decides on an item, as the entry point knows them: the name of the signed-in user, never blank
/// (E1.13).
/// </summary>
public sealed record Reviewer(string Name)
{
    public static readonly Reviewer TeamRule = new("team rule");

    public string Name { get; } = PlainText.IsBlank(Name)
        ? throw new ArgumentException("A reviewer has a name", nameof(Name))
        : Name;
}
