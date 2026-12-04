package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;
import java.math.BigDecimal;

/**
 * The confidence threshold a review holds its items' scores against (E4.3), and
 * whether the team space writes it validly: an invalid one counts as the
 * default 0.80 and is shown to be fixed; nothing is decided automatically on
 * it.
 */
public record ReviewThreshold(BigDecimal value, boolean valid) {
   /** The threshold of a team space that names none: 0.80, valid. */
   public static final ReviewThreshold UNSET = new ReviewThreshold(ConfidenceThreshold.unset().value(), true);
}
