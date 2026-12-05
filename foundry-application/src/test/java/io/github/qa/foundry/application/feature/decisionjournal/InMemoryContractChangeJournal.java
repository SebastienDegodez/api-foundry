package io.github.qa.foundry.application.feature.decisionjournal;

import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory contract changes journal of the acceptance tests (internal gateway,
 * in-memory by policy): one list per team space, in the order deliveries were
 * kept.
 */
public final class InMemoryContractChangeJournal implements ContractChangeJournal {
   private final Map<TeamSpaceId, List<ContractChangeDelivered>> journals = new HashMap<>();

   @Override
   public void record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered) {
      journals.computeIfAbsent(teamSpaceId, any -> new ArrayList<>()).add(delivered);
   }

   @Override
   public List<ContractChangeDelivered> deliveries(TeamSpaceId teamSpaceId) {
      return List.copyOf(journals.getOrDefault(teamSpaceId, List.of()));
   }
}
