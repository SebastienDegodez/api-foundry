namespace Foundry.Domain.Design;

/// <summary>
/// In how many of the objects (or calls) that could carry a field it was present: required when in all of them (PRD §8).
/// </summary>
public sealed record Presence(int Present, int Of)
{
    public bool Required() => Present == Of;
}
