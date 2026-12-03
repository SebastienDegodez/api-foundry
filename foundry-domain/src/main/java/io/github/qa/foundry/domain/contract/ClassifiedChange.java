package io.github.qa.foundry.domain.contract;

/**
 * One change a person reads, with its verdict by {@code diff.classifier v1}
 * (E1.14).
 */
public record ClassifiedChange(ContractChange change, ChangeVerdict verdict) {
}
