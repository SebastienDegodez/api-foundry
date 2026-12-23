namespace Foundry.Domain.ClientGeneration;

/// <summary>What the portal read of a comparison: where it stands, and the changes it classified.</summary>
public sealed record ComparisonReading(ComparisonStanding Standing, ClassifiedChanges Changes);
