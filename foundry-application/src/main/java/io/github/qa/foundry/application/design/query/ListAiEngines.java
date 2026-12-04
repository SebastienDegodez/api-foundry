package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the AI engines the instance enables and the one the space uses. */
public record ListAiEngines(TeamSpaceId teamSpaceId) {
}
