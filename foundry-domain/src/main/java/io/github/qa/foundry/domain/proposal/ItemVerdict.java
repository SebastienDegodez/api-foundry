package io.github.qa.foundry.domain.proposal;

/** A verdict on one item of a proposal, before it is stamped (E1.13). */
record ItemVerdict(ReviewItemKey key, Verdict verdict) {
}
