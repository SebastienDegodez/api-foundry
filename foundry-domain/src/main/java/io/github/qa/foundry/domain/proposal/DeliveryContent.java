package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;

/**
 * What leaves Foundry on approval: the content, without the examples of
 * rejected items, and the text of its pull request (E1.10, E1.13).
 */
public record DeliveryContent(ProposedContent content, PullRequestText description) {
   public ProposedFiles files() {
      return content.files();
   }

   BranchName deliveryBranch(ProposalId proposal) {
      return content.deliveryBranch(proposal);
   }

   /** {@code <file-name stem>-examples.zip}. */
   public ArchiveName archiveName() {
      return content.archiveName();
   }
}
