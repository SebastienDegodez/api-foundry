package io.github.qa.foundry.application.feature.contractfromtraffic;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.port.PreviewedTrafficContracts;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The previews kept within a scenario, by team space and digest: none expires
 * within it (the in-memory adapter's time and bounds are proven by the
 * foundry-infrastructure tests).
 */
final class KeptPreviews implements PreviewedTrafficContracts {
   private final Map<String, ConsolidatedContract> kept = new HashMap<>();

   @Override
   public void keep(TeamSpaceId teamSpaceId, String digest, ConsolidatedContract contract) {
      kept.put(teamSpaceId.value() + " " + digest, contract);
   }

   @Override
   public Optional<ConsolidatedContract> previewed(TeamSpaceId teamSpaceId, String digest) {
      return Optional.ofNullable(kept.get(teamSpaceId.value() + " " + digest));
   }
}
