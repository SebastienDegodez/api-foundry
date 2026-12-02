package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: how this team space links its Gherkin
 * scenarios to operations (E1.3, PRD §14).
 */
public record RetrieveGherkinMappings(TeamSpaceId teamSpaceId) {
}
