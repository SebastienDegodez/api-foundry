package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: what waits for a decision in a team space, over every proposal not yet
 * approved (E1.5; PRD §19, Vue d'ensemble, zones 1 and 5).
 */
public record SummarizeOpenProposals(TeamSpaceId teamSpaceId) {
}
