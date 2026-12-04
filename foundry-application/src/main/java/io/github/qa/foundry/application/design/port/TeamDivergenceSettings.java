package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.DivergenceHandling;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Gateway: « How does this team space follow its divergences up? » (E2.6,
 * E2.10, E2.13, PRD §10): the block {@code divergences} of its own
 * {@code .foundry/config.yaml}; the default for anything it does not set, or
 * sets to a value Foundry does not know.
 */
@FunctionalInterface
public interface TeamDivergenceSettings {
   DivergenceHandling handlingOf(TeamSpaceId teamSpaceId);
}
