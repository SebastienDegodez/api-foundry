package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.query.DivergenceReference;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person of the team space decides who is right on one divergence
 * ({@code contract-outdated}, {@code implementation-suspect}) or ignores its
 * rule for its API ({@code rule-ignored}) (E2.10, E2.6, principle 1).
 */
public record DecideDivergence(TeamSpaceId teamSpaceId, DivergenceReference divergence, String choice,
      Decider decider) {
}
