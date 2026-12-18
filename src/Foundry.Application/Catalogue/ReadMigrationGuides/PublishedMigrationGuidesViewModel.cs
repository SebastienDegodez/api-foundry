namespace Foundry.Application.Catalogue;

/// <summary>Read model of the migration guides published of an API (FR-304): each guide its owner team accepted, of a comparison still kept.</summary>
public sealed record PublishedMigrationGuidesViewModel(IReadOnlyList<MigrationGuideViewModel> Guides);
