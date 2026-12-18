namespace Foundry.Domain.Catalogue;

/// <summary>The heading of a notice to the consumers: the version proposed and when the comparison that found it was made (FR-303).</summary>
public sealed record NoticeHeading(NoticedVersion Version, DateTimeOffset NoticedAt);
