package io.github.qa.foundry.infrastructure.persistence.contract;

import io.github.qa.foundry.application.contract.port.AuditsKept;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The last audit of each contract, per team space, and the repository its git
 * contracts were read from, in the replica's memory (E1.9), until a persistence
 * story: like proposals, each replica keeps its own.
 */
public final class InMemoryContractAudits implements ContractAudits {
   private final Map<TeamSpaceId, KeptAudits> audits = new ConcurrentHashMap<>();

   @Override
   public void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
         List<ContractAudited> audited) {
      audits.computeIfAbsent(teamSpaceId, empty -> new KeptAudits()).replace(source, readFrom, audited);
   }

   @Override
   public AuditsKept kept(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(audits.get(teamSpaceId)).map(KeptAudits::kept)
            .orElseGet(() -> new AuditsKept(List.of(), Optional.empty()));
   }
}
