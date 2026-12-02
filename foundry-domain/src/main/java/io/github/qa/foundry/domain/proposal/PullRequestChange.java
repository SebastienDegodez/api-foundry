package io.github.qa.foundry.domain.proposal;

/**
 * What a pull request carries besides its branches (E1.5, E5.3): the files of
 * its one commit and its title and body; those of an approved snapshot (P-I7),
 * or the one revised file of a team folder change, which the base must still
 * hold as it was read.
 */
public record PullRequestChange(CommitFiles commit, PullRequestText description) {
}
