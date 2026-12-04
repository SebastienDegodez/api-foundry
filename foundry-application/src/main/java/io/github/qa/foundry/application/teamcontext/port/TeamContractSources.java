package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Gateway: « Which source does this team space designate primary? » (E2.4, PRD
 * §10): the key {@code sources.primary} of its {@code .foundry/config.yaml};
 * the repository when it names none.
 */
@FunctionalInterface
public interface TeamContractSources {
   PrimarySource primarySource(TeamSpaceId teamSpaceId);
}
