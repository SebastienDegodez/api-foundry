package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ReceptionSwitch;
import io.github.qa.foundry.domain.traffic.TrafficSettings;

/**
 * What the team's {@code .foundry/config.yaml} sets for its traffic: its body
 * aliases (E2.2), its retention (§11 Données) and whether it receives traffic
 * at all (E2.5); the standard settings when it sets none.
 */
public interface TeamTrafficSettings {
   TrafficSettings settingsOf(TeamSpaceId teamSpaceId);

   /**
    * Whether the team space receives traffic: on unless its team switched it off.
    */
   ReceptionSwitch receptionOf(TeamSpaceId teamSpaceId);
}
