package io.github.qa.foundry.domain.contract;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;

/**
 * The groups of audit rules a ruleset is made of (E1.9, E1.18): the rules of
 * {@code foundry}, always there, and the set {@code security}, inspired by the
 * OWASP API Top 10, that a team turns on.
 */
public enum RuleGroup {
   FOUNDRY {
      @Override
      public List<AuditRule> rules() {
         return List.of(new ReferencesRule(), new ErrorResponsesRule(), new ExamplesRule(), new NamingRule());
      }
   },
   SECURITY {
      @Override
      public List<AuditRule> rules() {
         return List.of(SecurityRule.values());
      }
   };

   /** Its rules, in ruleset order. */
   public abstract List<AuditRule> rules();

   /** The group written this way ({@code security}); none for any other text. */
   public static Optional<RuleGroup> named(String text) {
      return Arrays.stream(values()).filter(group -> group.identifier().equals(text)).findFirst();
   }

   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }

   /** Whether one of the rules of any group has this identifier. */
   public static boolean known(String rule) {
      return Arrays.stream(values()).flatMap(group -> group.rules().stream())
            .anyMatch(candidate -> candidate.descriptor().identity().id().equals(rule));
   }
}
