package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person discards for good a value the team space's traffic proposes
 * to its dictionaries (E4.7).
 */
public record DiscardObservedValue(TeamSpaceId teamSpaceId, String field, String value, String author) {
}
