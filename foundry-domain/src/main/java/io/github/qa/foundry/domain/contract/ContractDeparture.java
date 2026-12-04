package io.github.qa.foundry.domain.contract;

/**
 * One divergence a person judged the contract outdated on, or that the team's
 * mode lets go into the contract without a judgement (E2.10): where and why the
 * traffic departs from the contract.
 */
public record ContractDeparture(DepartedField field, DepartureCause cause) {
}
