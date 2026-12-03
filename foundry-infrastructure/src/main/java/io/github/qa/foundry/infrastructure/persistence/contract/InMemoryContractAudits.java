package io.github.qa.foundry.infrastructure.persistence.contract;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The last audit of each contract, per team space, in the replica's memory
 * (E1.9), until a persistence story: like proposals, each replica keeps its
 * own.
 */
public final class InMemoryContractAudits implements ContractAudits {
   private final Map<TeamSpaceId, Map<String, ContractAudited>> audits = new ConcurrentHashMap<>();

   @Override
   public void replace(TeamSpaceId teamSpaceId, SourceKind source, List<ContractAudited> audited) {
      Map<String, ContractAudited> space = audits.computeIfAbsent(teamSpaceId, empty -> new LinkedHashMap<>());
      synchronized (space) {
         space.values().removeIf(previous -> previous.source() == source);
         audited.forEach(audit -> space.put(audit.key(), audit));
      }
   }

   @Override
   public List<ContractAudited> of(TeamSpaceId teamSpaceId) {
      Map<String, ContractAudited> space = audits.getOrDefault(teamSpaceId, Map.of());
      synchronized (space) {
         return List.copyOf(space.values());
      }
   }
}
