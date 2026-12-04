package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.CorrelationView;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the Arazzo file of one workflow built from traffic, by its id, as the
 * person previewed it ({@code previewed}: the digest of its document) (E3.3,
 * E1.10).
 */
public record DownloadTrafficWorkflow(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation,
      String workflowId, String previewed) {
}
