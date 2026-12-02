package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.BranchName;

/**
 * What a proposal is about: the API, in its version, and the file-name stem.
 */
public record ProposalSubject(ApiIdentity api, FileStem fileStem) {
   BranchName deliveryBranch(ProposalId proposal) {
      return fileStem.deliveryBranch(proposal);
   }

   ArchiveName archiveName() {
      return fileStem.archiveName();
   }
}
