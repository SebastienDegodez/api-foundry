package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;

/**
 * Read Model: the consolidation of a flow, the name of its file, the SHA-256 of
 * its document (what the download must still hold) and the verdict of the
 * checks of E1.10 (E2.4).
 */
public record TrafficContractPreview(ConsolidatedContract contract, String file, String digest,
      DeliveryVerdict checks) {
}
