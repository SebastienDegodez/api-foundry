package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the Microcks test to run for an operation whose implementation a
 * person judged suspect (E2.10).
 */
public record ProposeMicrocksTest(TeamSpaceId teamSpaceId, ApiIdentity api, OperationKey operation) {
}
