package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: each contract a team space owns or shares compared with the calls of
 * its flows, field by field (E2.9, E2.11).
 */
public record ListFieldDivergences(TeamSpaceId teamSpaceId) {
}
