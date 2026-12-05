package io.github.qa.foundry.domain.proposal;

import java.time.Instant;

/**
 * The pull request an automatic merge takes, and when it began to await the
 * forge (E4.3).
 */
record MergeTarget(PullRequestLocation pullRequest, Instant since) {
}
