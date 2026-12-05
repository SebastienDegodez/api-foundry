package io.github.qa.foundry.application.proposal.port;

/**
 * Read model: what a forge reports of a pull request (E4.3): its number on the
 * forge, the commit at its head, whether it would merge it now, and its own
 * words: the merge commit once merged, otherwise why not.
 */
public record ForgePullRequestStatus(String number, String head, MergeReadiness readiness, String words) {
}
