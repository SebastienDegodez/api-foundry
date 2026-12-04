package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of Traffic observation's open host service: the window the traffic this
 * team space keeps covers, its retention (E2.18, §11 Données).
 */
public record RetrieveObservationWindow(TeamSpaceId teamSpaceId) {
}
