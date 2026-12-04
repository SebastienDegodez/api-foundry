package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person discards for good a value the team space's memory proposes
 * for promotion (E4.2).
 */
public record DiscardLearnedValue(TeamSpaceId teamSpaceId, String field, String value, String author) {
}
