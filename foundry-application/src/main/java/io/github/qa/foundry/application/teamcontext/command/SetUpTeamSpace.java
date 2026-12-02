package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;

/**
 * Command: record the choices of the caller's team space's first launch, run by
 * this person (E5.6).
 */
public record SetUpTeamSpace(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) {
}
