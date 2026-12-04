package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the values the team space observed in its traffic that it proposes to
 * its dictionaries (E4.7).
 */
public record ListDictionaryProposals(TeamSpaceId teamSpaceId) {
}
