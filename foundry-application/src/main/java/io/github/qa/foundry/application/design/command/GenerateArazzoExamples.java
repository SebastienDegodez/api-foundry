package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: give each step of an existing Arazzo document an example of the
 * contract coherent with the earlier steps, and submit the new ones for review
 * (E3.8, E3.4, E1.5). The Arazzo document is only read.
 */
public record GenerateArazzoExamples(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract,
      ArazzoDocument arazzo) {
}
