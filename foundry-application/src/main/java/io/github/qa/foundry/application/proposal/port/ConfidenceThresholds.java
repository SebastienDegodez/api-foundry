package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;
import java.math.BigDecimal;

/**
 * Gateway: « Under which confidence score is an item of this team space below
 * its threshold? » (E4.3, E5.3). The composition root answers it from Team
 * context's published {@code RetrieveConfidenceThreshold}: the key
 * {@code confidenceThreshold} of the team space's {@code .foundry/config.yaml},
 * 0.80 when absent. Evolution rule: additions only; the question and its answer
 * keep their meaning.
 */
@FunctionalInterface
public interface ConfidenceThresholds {
   /** The threshold of a team space that names none. */
   ConfidenceThresholds UNSET = teamSpaceId -> ConfidenceThreshold.unset().value();

   BigDecimal of(TeamSpaceId teamSpaceId);
}
