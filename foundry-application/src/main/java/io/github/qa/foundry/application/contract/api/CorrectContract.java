package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the corrected version of a contract the
 * caller's team space audited, by its key ({@code git:openapi.yaml}) (E1.9,
 * E1.15). Raises nothing, writes nothing.
 */
public record CorrectContract(TeamSpaceId teamSpaceId, String contract) {
}
