package io.github.qa.foundry.application.feature.decisionjournal;

import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory decision journal of the acceptance tests (internal gateway,
 * in-memory by policy): one list per team space, in the order decisions were
 * kept.
 */
public final class InMemoryDecisionJournal implements DecisionJournal {
   private final Map<TeamSpaceId, List<ProposalItemDecided>> journals = new HashMap<>();

   @Override
   public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
      journals.computeIfAbsent(teamSpaceId, any -> new ArrayList<>()).add(decided);
   }

   @Override
   public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
      return List.copyOf(journals.getOrDefault(teamSpaceId, List.of()));
   }
}
