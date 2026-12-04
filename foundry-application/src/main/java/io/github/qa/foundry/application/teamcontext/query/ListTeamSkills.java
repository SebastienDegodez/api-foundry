package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the skills and agents of the team space, for the Context screen (zone
 * 5, E4.1).
 */
public record ListTeamSkills(TeamSpaceId teamSpaceId) {
}
