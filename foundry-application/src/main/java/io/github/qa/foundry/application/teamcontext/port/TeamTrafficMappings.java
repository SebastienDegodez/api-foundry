package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;

/**
 * Reads the section {@code traffic} of the {@code .foundry/mappings.yaml} of
 * one team space, the flows it binds to an API (E2.4, PRD §10, §14); none when
 * the file, the section or its entries are missing or cannot be read.
 */
@FunctionalInterface
public interface TeamTrafficMappings {
   TrafficMappings traffic(TeamSpaceId teamSpaceId);
}
