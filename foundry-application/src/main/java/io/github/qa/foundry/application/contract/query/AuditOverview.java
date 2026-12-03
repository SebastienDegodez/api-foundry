package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.Ruleset;
import java.time.Instant;
import java.util.List;

/**
 * Read Model of the Audit screen's zones 1 and 2 (E1.9, E1.18): the team's
 * ruleset and the rules it disabled, each audited contract of the team space
 * with its counts and the time of its last audit, the sources that did not
 * answer the last run and the contracts it could not audit.
 */
public record AuditOverview(String ruleset, List<String> disabledRules, List<AuditSummary> contracts,
      List<String> unreached, List<String> unreadable) {
   public AuditOverview {
      disabledRules = List.copyOf(disabledRules);
      contracts = List.copyOf(contracts);
      unreached = List.copyOf(unreached);
      unreadable = List.copyOf(unreadable);
   }

   /**
    * The overview of these audits under this ruleset; the contracts left out of
    * the run by their key ({@code microcks:Order API-1.3.yaml}).
    */
   public static AuditOverview of(Ruleset ruleset, List<ContractAudited> audits, List<String> unreached,
         List<String> unreadable) {
      return new AuditOverview(ruleset.identity().text(),
            ruleset.rules().disabled().values().stream().map(RuleIdentity::text).toList(),
            audits.stream().map(AuditSummary::of).toList(), unreached, unreadable);
   }

   /** One audited contract: its key, API, source, artifact, counts and time. */
   public record AuditSummary(String key, String apiName, String apiVersion, String source, String artifact,
         long errors, long warnings, Instant auditedAt) {
      static AuditSummary of(ContractAudited audited) {
         Findings findings = audited.audit().report().findings();
         return new AuditSummary(audited.key(), audited.audit().contract().api().name().value(),
               audited.audit().contract().api().version().value(),
               audited.audit().contract().origin().source().identifier(),
               audited.audit().contract().origin().artifact(), findings.errors(), findings.warnings(),
               audited.auditedAt());
      }
   }
}
