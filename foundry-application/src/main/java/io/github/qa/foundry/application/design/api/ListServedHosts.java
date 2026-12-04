package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the hosts the contracts of a team space are
 * served at (E2.17), for Traffic observation's HAR import.
 */
public record ListServedHosts(TeamSpaceId teamSpaceId) {
}
