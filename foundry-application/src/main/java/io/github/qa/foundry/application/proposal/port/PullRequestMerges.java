package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.PullRequestLocation;

/**
 * Gateway to the forge a pull request Foundry opened lives on (E4.3, E1.5): «
 * What do you say of the pull request of this number? Merge it, expecting the
 * head commit Foundry pushed. » A merge is asked as any member would ask it:
 * never past a required check, a required review or a branch rule. Evolution
 * rule: additions only.
 */
public interface PullRequestMerges {
   /**
    * The status the forge reports now of the pull request of that number, with its
    * number and head as the forge names them; {@code Merged} once the forge merged
    * it, {@code Closed} when it was closed without a merge.
    */
   ForgePullRequestStatus statusOf(PullRequestLocation pullRequest);

   /**
    * Merges the pull request of that number, only while its head is still the
    * commit Foundry pushed: any other head makes it {@code Moved}. A forge that
    * completes the merge later answers {@code Pending}.
    */
   ForgeMergeResult merge(PullRequestLocation pullRequest);
}
