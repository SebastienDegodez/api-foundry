package io.github.qa.foundry.infrastructure.persistence.contract;

import io.github.qa.foundry.application.contract.port.AuditsKept;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * The audits of one team space by key, in the order they ran, and the
 * repository its git audits were read from, changed together.
 */
final class KeptAudits {
   private final Map<String, ContractAudited> byKey = new LinkedHashMap<>();
   private Optional<RepositoryName> repository = Optional.empty();

   KeptAudits() {
   }

   KeptAudits(AuditsKept kept) {
      kept.audits().forEach(audit -> byKey.put(audit.key(), audit));
      repository = kept.readFrom();
   }

   synchronized void replace(SourceKind source, Optional<RepositoryName> readFrom, List<ContractAudited> audited) {
      byKey.values().removeIf(previous -> previous.source() == source);
      audited.forEach(audit -> byKey.put(audit.key(), audit));
      if (source == SourceKind.GIT) {
         repository = readFrom;
      }
   }

   synchronized AuditsKept kept() {
      return new AuditsKept(List.copyOf(byKey.values()), repository);
   }
}
