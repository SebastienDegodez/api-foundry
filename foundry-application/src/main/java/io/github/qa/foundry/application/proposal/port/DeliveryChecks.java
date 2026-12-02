package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;

/**
 * Gateway: « Which checks of E1.10 does this candidate pass? » Answers one
 * result per check, in catalogue order. Evolution rule: additions only; a new
 * check comes at the end of the catalogue and a reader ignores the checks it
 * does not know.
 */
@FunctionalInterface
public interface DeliveryChecks {
   CheckReport check(DeliveryCandidate candidate);
}
