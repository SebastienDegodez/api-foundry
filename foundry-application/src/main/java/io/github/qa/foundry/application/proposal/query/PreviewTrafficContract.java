package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the OpenAPI document consolidated from the traffic of one flow, and
 * the checks of E1.10 on it, before anything leaves (E2.4).
 */
public record PreviewTrafficContract(TeamSpaceId teamSpaceId, String flow) {
}
