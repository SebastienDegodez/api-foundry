package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published query: the skills and agents the team space applies through its AI
 * (E4.1).
 */
public record RetrieveTeamSkills(TeamSpaceId teamSpaceId) {
}
