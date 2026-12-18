namespace Foundry.Domain.Catalogue;

/// <summary>What a migration guide is about: its identifier, and the breaking change of its comparison (FR-304).</summary>
public sealed record GuideSubject(MigrationGuideId Id, GuidedChange Change);
