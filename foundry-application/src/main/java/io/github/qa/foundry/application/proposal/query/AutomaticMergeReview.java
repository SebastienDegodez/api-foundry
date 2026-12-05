package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.MergeStatus;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import java.util.Optional;

/**
 * Read model: whether the team space allows automatic merge now, and the
 * automatic merge of a proposal, if Foundry took its pull request: the pull
 * request and where the merge stands (E4.3, §19 Revue zone 1).
 */
public record AutomaticMergeReview(boolean allowed, Optional<PullRequestLocation> pullRequest,
      Optional<MergeStatus> status) {
}
