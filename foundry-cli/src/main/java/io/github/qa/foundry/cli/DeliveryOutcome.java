package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import java.util.Optional;

/** The verdict of the checks and, when no check failed, the checked files. */
record DeliveryOutcome(DeliveryVerdict verdict, Optional<DeliveryExport> export) {
}
