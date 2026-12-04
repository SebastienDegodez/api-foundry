package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Gateway: « Under which confidence score is an item of this team space below
 * its threshold, and does the team space write that threshold validly? » (E4.3,
 * E5.3). The composition root answers it from Team context's published
 * {@code RetrieveConfidenceThreshold}: the key {@code confidenceThreshold} of
 * the team space's {@code .foundry/config.yaml}, 0.80 when absent, 0.80 marked
 * not valid when written wrongly or unreadable. Evolution rule: additions only;
 * the question and its answer keep their meaning.
 */
@FunctionalInterface
public interface ConfidenceThresholds {
   /** The threshold of every team space, for a reader that holds none: 0.80. */
   ConfidenceThresholds UNSET = teamSpaceId -> ReviewThreshold.UNSET;

   ReviewThreshold of(TeamSpaceId teamSpaceId);
}
