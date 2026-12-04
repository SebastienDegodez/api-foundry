package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the minimal patch that brings one API's
 * contract in line with its traffic, once judged outdated (E2.10, E2.13,
 * E1.15).
 */
public record UpdateContractToTraffic(TeamSpaceId teamSpaceId, ApiIdentity api) {
}
