package io.github.qa.foundry.domain.proposal;

/**
 * The gateways a correction goes through (E5.1, E5.5): the conformance that
 * refuses a value out of contract, then the corrector that writes it into the
 * example.
 */
public record ExampleEditing(ValueConformance conformance, ExampleCorrector corrector) {
}
