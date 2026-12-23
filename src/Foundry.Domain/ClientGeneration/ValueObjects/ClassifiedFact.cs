namespace Foundry.Domain.ClientGeneration;

/// <summary>What changed, and how the portal classified it (FR-301).</summary>
public sealed record ClassifiedFact(ChangedFact Fact, ChangeRuling Ruling);
