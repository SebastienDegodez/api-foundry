package io.github.qa.foundry.application.contract.query;

import java.util.List;

/**
 * Read Model of the team's audit rules (E1.18), zone 2 of the Context screen:
 * the ruleset and each of its rules, in ruleset order, with its version, family
 * and the setting the team gave it ({@code error}, {@code warning},
 * {@code disabled}).
 */
public record AuditRuleList(String ruleset, List<AuditRuleRow> rules) {
   public AuditRuleList {
      rules = List.copyOf(rules);
   }

   /**
    * One rule: {@code audit.naming}, its version, its family, its setting, and the
    * OWASP category of a security rule ({@code API2:2023}), empty for the others.
    */
   public record AuditRuleRow(String rule, int version, String family, String setting, String category) {
   }
}
