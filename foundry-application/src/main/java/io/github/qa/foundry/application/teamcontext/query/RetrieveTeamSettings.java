package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the settings of a team space (E1.7, PRD §10). */
public record RetrieveTeamSettings(TeamSpaceId teamSpaceId) {
}
