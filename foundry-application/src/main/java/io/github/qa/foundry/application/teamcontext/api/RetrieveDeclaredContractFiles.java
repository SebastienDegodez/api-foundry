package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: which files of which repository hold the
 * contracts of this team space, as its first launch recorded them (E1.9, E5.6).
 */
public record RetrieveDeclaredContractFiles(TeamSpaceId teamSpaceId) {
}
