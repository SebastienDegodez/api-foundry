package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * A path decisions journal no person wrote in: the traffic candidates as
 * observed.
 */
public final class NoPathDecisions implements PathDecisionJournal {
   @Override
   public void record(TeamSpaceId teamSpaceId, PathPatternDecided decided) {
      throw new UnsupportedOperationException("the traffic reception scenarios take no path decision");
   }

   @Override
   public List<PathPatternDecided> decisions(TeamSpaceId teamSpaceId) {
      return List.of();
   }
}
