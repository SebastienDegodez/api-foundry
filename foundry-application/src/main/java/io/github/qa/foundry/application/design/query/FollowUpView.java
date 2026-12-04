package io.github.qa.foundry.application.design.query;

import java.util.Optional;

/**
 * The follow-up of one divergence (E2.6, E2.10): the divergence, the treatment
 * of its rule ({@code ignore}, {@code signal}, {@code require-decision}),
 * whether it raises an alert, when its pull request comes ({@code none},
 * {@code on-demand}, {@code with-alert}, {@code only}), whether it awaits a
 * person's decision, and the last choice on it ({@code none} or the choice)
 * with who made it and when.
 */
public record FollowUpView(DivergenceReference divergence, String treatment, boolean alert, String pullRequest,
      boolean awaitsDecision, String choice, Optional<String> decider, Optional<String> decidedAt) {
}
