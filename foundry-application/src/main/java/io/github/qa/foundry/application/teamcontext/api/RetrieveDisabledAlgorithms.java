package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published query: the identifiers of the algorithms the team space switched
 * off in its {@code config.yaml} (E1.12, E5.3).
 */
public record RetrieveDisabledAlgorithms(TeamSpaceId teamSpaceId) {
}
