package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;

/**
 * The repositories an administrator bound to each team space, a setting of the
 * instance (E5.6, §11 Isolation); none when the setting names none.
 */
@FunctionalInterface
public interface TeamBindings {
   BoundRepositories repositoriesOf(TeamSpaceId teamSpaceId);
}
