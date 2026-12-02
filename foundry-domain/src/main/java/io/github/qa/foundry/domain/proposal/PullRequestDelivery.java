package io.github.qa.foundry.domain.proposal;

import java.util.List;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * What a forge receives to open a pull request (E1.5): its branches and its
 * change, the files and the title and body; for a proposal, its approved
 * snapshot is their only source (P-I7).
 */
public record PullRequestDelivery(PullRequestBranches branches, PullRequestChange change) {
   /**
    * The pull request of this proposal's approved snapshot onto this base, from
    * the branch {@code foundry/<file-name stem>-<proposal>}.
    */
   public static PullRequestDelivery of(RepositoryBranch base, ProposalId proposal, ApprovedSnapshot snapshot) {
      return new PullRequestDelivery(new PullRequestBranches(base, snapshot.deliveryBranch(proposal)),
            new PullRequestChange(CommitFiles.of(snapshot.files()), snapshot.description()));
   }

   /**
    * The pull request of a team folder change onto this base, from the branch of
    * the revised file (E5.3).
    */
   public static PullRequestDelivery of(RepositoryBranch base, RevisedFile file, PullRequestText description) {
      return new PullRequestDelivery(new PullRequestBranches(base, file.branch()),
            new PullRequestChange(file.commit(), description));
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
      return change.commit().files();
   }

   /**
    * The files the base must hold as they were read, else nothing is written
    * (E5.3).
    */
   public List<BaseFile> expected() {
      return change.commit().expected();
   }

   /** The pull request's title and body. */
   public PullRequestText description() {
      return change.description();
   }
}
