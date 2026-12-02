package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * What the submitting context could not cover: the operation, the field (empty
 * for the whole operation), the technique and algorithm that tried, and why.
 */
public record CoverageGap(OperationKey operation, String field, Provenance provenance, String reason) {
}
