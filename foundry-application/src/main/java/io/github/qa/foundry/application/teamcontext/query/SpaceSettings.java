package io.github.qa.foundry.application.teamcontext.query;

/**
 * Read model: the pull request language of a team space (§11 Languages) and how
 * many days it keeps the traffic it receives (§11 Données, H3), with the bounds
 * of the retention. A value {@code config.yaml} holds but that is not one is
 * given as written, marked not valid, so that it can be fixed.
 */
public record SpaceSettings(String language, boolean languageValid, String retentionDays, boolean retentionValid,
      long retentionMinimum, long retentionMaximum) {
}
