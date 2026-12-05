package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.application.proposal.port.AutomaticMerges;
import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The automatic merges of the replica, in its memory, which its retries follow
 * (E4.3): one per proposal of a team space, the last one saved.
 */
public final class InMemoryAutomaticMerges implements AutomaticMerges {
   private final Map<String, AutomaticMerge> merges = new ConcurrentHashMap<>();

   @Override
   public void save(AutomaticMerge merge) {
      merges.put(key(merge.proposalId(), merge.teamSpaceId()), merge);
   }

   @Override
   public Optional<AutomaticMerge> find(ProposalId proposal, TeamSpaceId teamSpace) {
      return Optional.ofNullable(merges.get(key(proposal, teamSpace)));
   }

   @Override
   public List<AutomaticMerge> awaiting() {
      return merges.values().stream().filter(AutomaticMerge::isAwaiting).toList();
   }

   private static String key(ProposalId proposal, TeamSpaceId teamSpace) {
      return teamSpace.value() + "\n" + proposal.value();
   }
}
