package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import java.time.Instant;
import java.util.List;

/**
 * Read Model of the Audit screen's zone 2 (E1.9): the ruleset, each audited
 * contract of the team space with its counts and the time of its last audit,
 * and the sources that did not answer the last run.
 */
public record AuditOverview(String ruleset, List<AuditSummary> contracts, List<String> unreached) {
   public AuditOverview {
      contracts = List.copyOf(contracts);
      unreached = List.copyOf(unreached);
   }

   /** The overview of these audits under this ruleset. */
   public static AuditOverview of(RuleIdentity ruleset, List<ContractAudited> audits, List<String> unreached) {
      return new AuditOverview(ruleset.text(), audits.stream().map(AuditSummary::of).toList(), unreached);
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
