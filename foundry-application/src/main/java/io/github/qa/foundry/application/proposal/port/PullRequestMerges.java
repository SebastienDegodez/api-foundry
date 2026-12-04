package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.PullRequestBranches;

/**
 * Gateway to the forge a pull request Foundry opened lives on (E4.3, E1.5): «
 * What do you say of the open pull request from this branch onto this base?
 * Merge it, expecting this head commit. » A merge is asked as any member would
 * ask it: never past a required check, a required review or a branch rule.
 * Evolution rule: additions only.
 */
public interface PullRequestMerges {
   /**
    * The pull request's status as the forge reports it now; {@code Closed} when no
    * open pull request goes from that branch onto that base.
    */
   ForgePullRequestStatus statusOf(PullRequestBranches pullRequest);

   /**
    * Merges the pull request the status read, only while its head is still the
    * commit read: a commit pushed since makes it {@code Moved}.
    */
   ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus status);
}
