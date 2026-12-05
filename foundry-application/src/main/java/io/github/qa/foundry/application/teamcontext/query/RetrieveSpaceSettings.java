package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the settings of a team space the Settings screen shows (PRD §19, §10):
 * its pull request language and the retention of its traffic.
 */
public record RetrieveSpaceSettings(TeamSpaceId teamSpaceId) {
}
