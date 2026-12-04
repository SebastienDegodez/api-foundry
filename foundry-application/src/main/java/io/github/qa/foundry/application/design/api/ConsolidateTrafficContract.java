package io.github.qa.foundry.application.design.api;

import java.util.OptionalInt;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of Test design's open host service: the OpenAPI document consolidated
 * from the traffic of one flow of the team space that has no contract (E2.4),
 * the flow named by its {@code service.name} as observed; {@code until}, when
 * given, the number of its calls read, in arrival order: the cut-off of a
 * preview, so that calls that came since never change the document.
 */
public record ConsolidateTrafficContract(TeamSpaceId teamSpaceId, String flow, OptionalInt until) {
   public ConsolidateTrafficContract(TeamSpaceId teamSpaceId, String flow) {
      this(teamSpaceId, flow, OptionalInt.empty());
   }
}
