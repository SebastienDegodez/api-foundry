namespace Foundry.Domain.Design;

/// <summary>An amount of what a consolidation spends: places, each a field of the document, and characters of body text read.</summary>
internal readonly record struct Quota(int Places, long Characters)
{
    internal bool Covers(Quota cost) => Places >= cost.Places && Characters >= cost.Characters;

    internal Quota Less(Quota cost) => new(Places - cost.Places, Characters - cost.Characters);
}
