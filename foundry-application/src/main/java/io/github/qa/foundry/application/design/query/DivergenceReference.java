package io.github.qa.foundry.application.design.query;

/**
 * Published language: one divergence as {@link FieldDivergenceList} lists it
 * (E2.9): its API, its operation, its part, location and field, and its rule.
 */
public record DivergenceReference(String apiName, String apiVersion, String operation, String part, String location,
      String field, String rule) {
}
