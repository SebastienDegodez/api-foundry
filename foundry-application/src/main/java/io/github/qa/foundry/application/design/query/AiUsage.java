package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Read model of zone 4 of the Administration screen (§11 Audit): the calls per
 * provider over the period, the latest calls of every team space, newest first,
 * the team spaces whose journal could not be read whole, and whether the
 * journals could be listed at all: when they could not, nothing is counted.
 */
public record AiUsage(List<ProviderCalls> providers, List<AiCallEntry> latest, List<TeamSpaceId> unreadable,
      boolean listed) {
   public AiUsage {
      providers = List.copyOf(providers);
      latest = List.copyOf(latest);
      unreadable = List.copyOf(unreadable);
   }

   public AiUsage(List<ProviderCalls> providers, List<AiCallEntry> latest, List<TeamSpaceId> unreadable) {
      this(providers, latest, unreadable, true);
   }

   /** The usage of journals that could not be listed: none, and said so. */
   public static AiUsage unlisted() {
      return new AiUsage(List.of(), List.of(), List.of(), false);
   }
}
