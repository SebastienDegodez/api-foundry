package io.github.qa.foundry.domain.proposal;

/**
 * What an automatic merge is about: a proposal, and the pull request Foundry
 * opened for it with the moment the merge began to await the forge (E4.3).
 */
record MergeSubject(ProposalIdentity proposal, MergeTarget target) {
}
