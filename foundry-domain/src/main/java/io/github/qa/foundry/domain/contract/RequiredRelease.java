package io.github.qa.foundry.domain.contract;

/**
 * A field taken out of its object's {@code required} list, since the traffic
 * leaves it out (E2.10, E1.15).
 */
public record RequiredRelease(DepartedField field) implements ContractEdit {
}
