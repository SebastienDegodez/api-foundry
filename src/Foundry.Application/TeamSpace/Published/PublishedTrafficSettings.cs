namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// What a team space's <c>.foundry/config.yaml</c> sets for its traffic (E2.2, §11 Données): the span attributes that may
/// carry the request body and the response body, the OpenTelemetry name first and then the team's aliases, and the days
/// it keeps the traffic, from 1 to 30.
/// </summary>
public sealed record PublishedTrafficSettings(IReadOnlyList<string> RequestBodyAttributes, IReadOnlyList<string> ResponseBodyAttributes, int RetentionDays);
