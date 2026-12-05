package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the algorithm catalogue as a team space sees it, each algorithm with
 * its version and whether the team keeps it on (E1.12, PRD §19 Contexte, zone
 * 2).
 */
public record ListAlgorithms(TeamSpaceId teamSpaceId) {
}
