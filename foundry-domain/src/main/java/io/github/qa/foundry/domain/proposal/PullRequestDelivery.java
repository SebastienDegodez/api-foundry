package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * What a forge receives to open a pull request (E1.5): the base branch it is
 * opened onto and the approved snapshot, the only source of its branch, files,
 * title and body (P-I7).
 */
public record PullRequestDelivery(RepositoryBranch base, ApprovedSnapshot snapshot) {
   /** The branch to create, {@code foundry/<file-name stem>}. */
   public BranchName branch() {
      return snapshot.deliveryBranch();
   }

   /** The files of one commit, at their repository paths. */
   public ProposedFiles files() {
      return snapshot.files();
   }

   /** The pull request's title and body, frozen at approval (P-I6). */
   public PullRequestText description() {
      return snapshot.description();
   }
}
