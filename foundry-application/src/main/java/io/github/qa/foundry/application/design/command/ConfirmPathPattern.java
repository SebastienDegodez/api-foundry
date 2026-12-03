package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person confirms a proposed path pattern of their team space
 * (E2.12).
 */
public record ConfirmPathPattern(TeamSpaceId teamSpaceId, String pattern, Decider decider) {
}
