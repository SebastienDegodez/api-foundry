package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;

/**
 * What one pipeline run answered: the contract's overview, the coverage per
 * operation and the outcome of the delivery checks.
 */
record PipelineResult(ContractOverview overview, OperationCoverageReport coverage, DeliveryOutcome delivery) {
}
