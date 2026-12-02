package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import java.util.Optional;

/**
 * What one pipeline run answered: the contract's overview, the coverage per
 * operation, the verdict of the checks and, when no check failed, the checked
 * files.
 */
record PipelineResult(ContractOverview overview, OperationCoverageReport coverage, DeliveryVerdict verdict,
      Optional<DeliveryExport> export) {
}
