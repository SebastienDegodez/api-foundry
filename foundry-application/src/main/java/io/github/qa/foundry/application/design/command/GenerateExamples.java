package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: design the nominal examples of a contract and submit them for review
 * (E1.2, E1.5, E1.8).
 */
public record GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract) {
}
