package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * Published record: what a submitting context could not cover, the field (empty
 * for the whole operation), the technique and algorithm that tried, and the
 * reason code.
 */
public record CoverageGapDraft(OperationKey operation, String field, String technique, Optional<AlgorithmRef> algorithm,
      String reason) {
}
