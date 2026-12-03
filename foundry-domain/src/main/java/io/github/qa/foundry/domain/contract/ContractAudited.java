package io.github.qa.foundry.domain.contract;

import java.time.Instant;

/**
 * Domain event: a contract of a team space was audited (E1.9). The store keeps
 * the last one per contract key.
 */
public record ContractAudited(ContractAudit audit, Instant auditedAt) {
   public String key() {
      return audit.contract().key();
   }

   /** The source the audited contract was read from. */
   public SourceKind source() {
      return audit.contract().origin().source();
   }
}
