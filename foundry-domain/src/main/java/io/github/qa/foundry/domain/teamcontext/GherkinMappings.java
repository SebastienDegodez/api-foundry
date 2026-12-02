package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * The section {@code gherkin} of a team's {@code .foundry/mappings.yaml} (PRD
 * §10, §14): its scenario references and its step patterns, each linked to an
 * operation, in file order. None without file or section.
 */
public record GherkinMappings(List<GherkinMapping> scenarios, List<GherkinMapping> steps) {
   public GherkinMappings {
      scenarios = List.copyOf(scenarios);
      steps = List.copyOf(steps);
   }

   public static GherkinMappings none() {
      return new GherkinMappings(List.of(), List.of());
   }
}
