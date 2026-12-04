package io.github.qa.foundry.application.proposal.query;

import java.util.OptionalInt;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the file of the OpenAPI document consolidated from the traffic of one
 * flow, only as previewed: {@code previewed} is the digest of the preview the
 * person read, {@code until} the number of calls of the flow it read (E2.4,
 * E1.10), so that calls received since do not change the file.
 */
public record DownloadTrafficContract(TeamSpaceId teamSpaceId, String flow, String previewed, OptionalInt until) {
   public DownloadTrafficContract(TeamSpaceId teamSpaceId, String flow, String previewed) {
      this(teamSpaceId, flow, previewed, OptionalInt.empty());
   }
}
