package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: what a member of a team space can edit in its folder (E5.3), and where
 * a change can be opened (§11 Isolation).
 */
public record RetrieveTeamFolder(TeamSpaceId teamSpaceId) {
}
