package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;

/** Query: what does this contract hold? (E1.1, E1.11) */
public record InspectContract(ContractDocument contract) {
}
