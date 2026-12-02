package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;

/**
 * Reads the repositories a team space's settings allow (E1.1, E1.5, §11
 * Isolation); none when its settings name none.
 */
@FunctionalInterface
public interface TeamRepositories {
   AllowedRepositories repositories(TeamSpaceId teamSpaceId);
}
