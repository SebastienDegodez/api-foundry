package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the dictionaries of a team space (PRD §11 Isolation). */
public record ListDictionaries(TeamSpaceId teamSpaceId) {
}
