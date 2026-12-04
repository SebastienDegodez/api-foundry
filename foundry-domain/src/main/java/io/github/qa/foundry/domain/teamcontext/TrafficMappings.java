package io.github.qa.foundry.domain.teamcontext;

import java.util.List;

/**
 * The section {@code traffic} of a team's {@code .foundry/mappings.yaml} (PRD
 * §10, §14), in file order. None without file or section.
 */
public record TrafficMappings(List<TrafficMapping> values) {
   public TrafficMappings {
      values = List.copyOf(values);
   }

   public static TrafficMappings none() {
      return new TrafficMappings(List.of());
   }
}
