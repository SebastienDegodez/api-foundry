package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Read model of zone 4 of the Administration screen (§11 Audit): the calls per
 * provider over the period, the latest calls of every team space, newest first,
 * and the team spaces whose journal could not be read whole.
 */
public record AiUsage(List<ProviderCalls> providers, List<AiCallEntry> latest, List<TeamSpaceId> unreadable) {
   public AiUsage {
      providers = List.copyOf(providers);
      latest = List.copyOf(latest);
      unreadable = List.copyOf(unreadable);
   }
}
