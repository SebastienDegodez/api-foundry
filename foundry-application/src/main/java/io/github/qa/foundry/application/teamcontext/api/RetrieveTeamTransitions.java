package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the transitions this team space declares
 * between the states of its resources, in
 * {@code .foundry/dictionaries/transitions.yaml} (E3.5, §14).
 */
public record RetrieveTeamTransitions(TeamSpaceId teamSpaceId) {
}
