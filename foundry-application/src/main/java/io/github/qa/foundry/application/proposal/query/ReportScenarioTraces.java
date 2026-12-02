package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: how many Gherkin scenarios of a proposal are traced to an example that
 * would leave, on the scenarios read (E1.3, E5.2).
 */
public record ReportScenarioTraces(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
