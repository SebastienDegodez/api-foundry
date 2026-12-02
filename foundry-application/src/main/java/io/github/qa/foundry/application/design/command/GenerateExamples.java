package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: design the examples of a contract (nominal, declared errors, one
 * negative per constraint) and submit them for review (E1.2, E1.5, E1.8,
 * E1.17).
 */
public record GenerateExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract) {
}
