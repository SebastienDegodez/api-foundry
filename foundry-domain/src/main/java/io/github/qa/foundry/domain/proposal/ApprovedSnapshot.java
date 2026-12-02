package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;

/**
 * What was checked and frozen at approval (P-I2, P-I5): the content without the
 * examples of rejected items and its pull request text, edited or generated
 * (P-I6). The only source of what leaves Foundry.
 */
public record ApprovedSnapshot(DeliveryContent content) {
   /** {@code <file-name stem>-examples.zip}. */
   public ArchiveName archiveName() {
      return content.archiveName();
   }

   public ProposedFiles files() {
      return content.files();
   }

   /** The pull request text frozen with the files. */
   public PullRequestText description() {
      return content.description();
   }

   /** The branch a pull request of this snapshot is opened from. */
   public BranchName deliveryBranch(ProposalId proposal) {
      return content.deliveryBranch(proposal);
   }
}
