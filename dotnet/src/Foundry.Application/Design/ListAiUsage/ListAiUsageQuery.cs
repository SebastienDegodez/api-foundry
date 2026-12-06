namespace Foundry.Application.Design;

/// <summary>Query of the administrator: the AI calls of every team space since this time (§11 Audit).</summary>
public sealed record ListAiUsageQuery(DateTimeOffset Since);
