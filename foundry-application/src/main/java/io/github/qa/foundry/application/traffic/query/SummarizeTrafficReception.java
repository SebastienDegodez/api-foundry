package io.github.qa.foundry.application.traffic.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the traffic listener of this team space as its Sources screen shows it
 * (PRD §19, Sources, zones 3 and 4): what it received and how it reads it
 * (E2.2, E2.7).
 */
public record SummarizeTrafficReception(TeamSpaceId teamSpaceId) {
}
