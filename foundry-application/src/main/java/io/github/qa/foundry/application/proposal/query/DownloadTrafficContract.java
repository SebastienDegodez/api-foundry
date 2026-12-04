package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the file of the OpenAPI document consolidated from the traffic of one
 * flow, only as previewed: {@code previewed} is the digest of the preview the
 * person read (E2.4, E1.10).
 */
public record DownloadTrafficContract(TeamSpaceId teamSpaceId, String flow, String previewed) {
}
