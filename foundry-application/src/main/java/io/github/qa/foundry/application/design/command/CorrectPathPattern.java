package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person corrects a path pattern of their team space into the one it
 * should be, a parameter renamed or written as its fixed segment (E2.12).
 */
public record CorrectPathPattern(TeamSpaceId teamSpaceId, String proposed, String corrected, Decider decider) {
}
