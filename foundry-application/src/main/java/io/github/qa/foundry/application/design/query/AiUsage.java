package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import java.util.List;

/**
 * Read model of zone 4 of the Administration screen (§11 Audit): the calls per
 * provider over the period, and the latest calls of every team space, newest
 * first.
 */
public record AiUsage(List<ProviderCalls> providers, List<AiCallEntry> latest) {
   public AiUsage {
      providers = List.copyOf(providers);
      latest = List.copyOf(latest);
   }
}
