package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: submit the candidate examples traffic gave one API of the team space
 * for review, each attached to its operation (E2.3, E1.5).
 */
public record ProposeTrafficExamples(String proposalId, TeamSpaceId teamSpaceId, ApiIdentity api) {
}
