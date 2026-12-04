package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service, for Contract governance: what the contract of
 * one API departs from in its traffic, once judged outdated (E2.10, E2.13).
 */
public record RetrieveContractDepartures(TeamSpaceId teamSpaceId, ApiIdentity api) {
}
