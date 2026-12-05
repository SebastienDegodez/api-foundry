package io.github.qa.foundry.application.proposal.port;

/**
 * Read model: the answer of a forge to a merge (E4.3): the merge commit once
 * merged, otherwise its own words.
 */
public record ForgeMergeResult(ForgeMergeOutcome outcome, String words) {
}
