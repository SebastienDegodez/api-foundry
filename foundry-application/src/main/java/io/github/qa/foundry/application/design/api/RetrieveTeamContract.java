package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: one contract of a team space as its source
 * holds it now (E1.9, E1.15): its source ({@code microcks} or {@code git}), its
 * artifact and the API it names.
 */
public record RetrieveTeamContract(TeamSpaceId teamSpaceId, String source, String artifact, ApiIdentity api) {
}
