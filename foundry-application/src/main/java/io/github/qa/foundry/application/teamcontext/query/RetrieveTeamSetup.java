package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the first launch of the caller's team space (E5.6). */
public record RetrieveTeamSetup(TeamSpaceId teamSpaceId) {
}
