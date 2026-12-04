package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query: the contract with the links deduced from traffic added, only as the
 * person previewed it ({@code previewed}, the SHA-256 of the patched contract)
 * (E3.7).
 */
public record DownloadContractLinks(TeamSpaceId teamSpaceId, ContractDocument contract, List<FeatureDocument> features,
      String previewed) {
   public DownloadContractLinks {
      features = List.copyOf(features);
   }
}
