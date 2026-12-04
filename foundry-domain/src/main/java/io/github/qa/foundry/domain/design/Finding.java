package io.github.qa.foundry.domain.design;

/** One divergence one call shows: where it is and what the call tells of it. */
record Finding(DivergenceKey key, FindingDetail detail) {
}
