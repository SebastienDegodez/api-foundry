package io.github.qa.foundry.domain.contract;

import java.util.EnumSet;
import java.util.List;
import java.util.Set;

/**
 * The groups of rules of one ruleset (E1.18): {@code foundry} always, and those
 * a team turns on.
 */
public record RuleGroups(Set<RuleGroup> values) {
   public RuleGroups {
      values = Set.copyOf(values);
   }

   /** The rules of its groups, in group order then ruleset order. */
   public List<AuditRule> rules() {
      return EnumSet.copyOf(values).stream().flatMap(group -> group.rules().stream()).toList();
   }

   /** Whether one of its rules has this identifier ({@code audit.naming}). */
   public boolean hold(String rule) {
      return rules().stream().anyMatch(candidate -> candidate.descriptor().identity().id().equals(rule));
   }
}
