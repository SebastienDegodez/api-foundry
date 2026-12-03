package io.github.qa.foundry.application.teamcontext.api;

import java.util.List;
import java.util.Map;

/**
 * Published language: what a team wrote in its
 * {@code .foundry/rules/audit.yaml} (E1.18), as plain text: the version of its
 * ruleset (from 1), the sets of rules it turns on ({@code security}) and the
 * setting of each rule it names ({@code audit.naming: disabled}). Contract
 * governance decides what they mean.
 */
public record AuditRuleChoices(int version, List<String> sets, Map<String, String> levels) {
   public AuditRuleChoices {
      sets = List.copyOf(sets);
      levels = Map.copyOf(levels);
   }
}
