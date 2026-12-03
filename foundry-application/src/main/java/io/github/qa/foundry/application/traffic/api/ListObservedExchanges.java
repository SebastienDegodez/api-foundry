package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of Traffic observation's open host service: the exchanges this team
 * space received and still keeps, in arrival order (E2.3, E2.7, §11 Données).
 */
public record ListObservedExchanges(TeamSpaceId teamSpaceId) {
}
