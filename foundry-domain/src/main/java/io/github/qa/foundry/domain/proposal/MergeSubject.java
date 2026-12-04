package io.github.qa.foundry.domain.proposal;

/**
 * What an automatic merge is about: a proposal and the pull request Foundry
 * opened for it (E4.3).
 */
record MergeSubject(ProposalIdentity proposal, PullRequestLocation pullRequest) {
}
