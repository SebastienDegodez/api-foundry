package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * What a forge receives to open a pull request (E1.5): its branches and the
 * approved snapshot, the only source of its files, title and body (P-I7).
 */
public record PullRequestDelivery(PullRequestBranches branches, ApprovedSnapshot snapshot) {
   /**
    * The pull request of this proposal's approved snapshot onto this base, from
    * the branch {@code foundry/<file-name stem>-<proposal>}.
    */
   public static PullRequestDelivery of(RepositoryBranch base, ProposalId proposal, ApprovedSnapshot snapshot) {
      return new PullRequestDelivery(new PullRequestBranches(base, snapshot.deliveryBranch(proposal)), snapshot);
   }

   /** The branch the pull request is opened onto, in its repository. */
   public RepositoryBranch base() {
      return branches.base();
   }

   /** The branch to create. */
   public BranchName branch() {
      return branches.head();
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
