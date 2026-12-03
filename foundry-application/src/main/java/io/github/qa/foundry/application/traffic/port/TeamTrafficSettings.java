package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.TrafficSettings;

/**
 * What the team's {@code .foundry/config.yaml} sets for its traffic: its body
 * aliases (E2.2) and its retention (§11 Données); the standard settings when it
 * sets none.
 */
public interface TeamTrafficSettings {
   TrafficSettings settingsOf(TeamSpaceId teamSpaceId);
}
