package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ServedHosts;

/**
 * The hosts the contracts of a team space are served at, the scope of a HAR
 * import (E2.17). Traffic observation reads no contract: the composition root
 * answers it through Test design's open host service. Refuses with
 * {@link ContractSourcesUnreachable} when a source of the contracts did not
 * answer.
 */
@FunctionalInterface
public interface ApiHosts {
   ServedHosts servedTo(TeamSpaceId teamSpaceId);
}
