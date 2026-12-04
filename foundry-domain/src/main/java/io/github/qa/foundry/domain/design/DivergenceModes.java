package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Map;

/**
 * The mode a team follows its divergences up with, and the APIs it overrides it
 * for (E2.10).
 */
public record DivergenceModes(DivergenceMode team, Map<ApiIdentity, DivergenceMode> apis) {
   public DivergenceModes {
      apis = Map.copyOf(apis);
   }

   public static DivergenceModes standard() {
      return new DivergenceModes(DivergenceMode.ALERT_PULL_REQUEST_ON_DEMAND, Map.of());
   }

   /** The mode of this API: its own, else the team's. */
   public DivergenceMode of(ApiIdentity api) {
      return apis.getOrDefault(api, team);
   }
}
