package io.github.qa.foundry.domain.proposal;

/** The contract file a pull request changes, and how (E1.9, E2.10). */
public record ChangedContract(ContractChange change, DocumentPath file) {
}
