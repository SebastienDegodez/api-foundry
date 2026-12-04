package io.github.qa.foundry.app.traffic;

/**
 * A decision on one divergence, as the divergence detail sends it: the
 * divergence as listed (its API, operation, part, location, field and rule) and
 * the choice, {@code contract-outdated}, {@code implementation-suspect} or
 * {@code rule-ignored} (E2.10).
 */
public record DivergenceDecisionRequest(String apiName, String apiVersion, String operation, String part,
      String location, String field, String rule, String choice) {
}
