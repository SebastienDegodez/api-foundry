package io.github.qa.foundry.application.contract.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.List;
import java.util.Optional;

/**
 * Published language: the corrected version of an audited contract (E1.9,
 * E1.15): its key, the API it names, its source and path, the repository branch
 * it was read from (git only), its current and revised text, and one correction
 * per finding of its last audit, in their order.
 */
public record ContractCorrection(String contract, ApiIdentity api, String source, String path,
      Optional<RepositoryBranch> branch, String current, String revised, List<FindingCorrectionView> corrections) {
   public ContractCorrection {
      corrections = List.copyOf(corrections);
   }

   /** How many findings are corrected. */
   public long corrected() {
      return corrections.stream().filter(FindingCorrectionView::corrected).count();
   }
}
