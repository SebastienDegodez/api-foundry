package io.github.qa.foundry.domain.design;

/**
 * The example a step of an existing Arazzo is given: its operation and named
 * example, and whether it is reused or designed with the values it takes.
 */
public record GivenExample(ChosenExample chosen, ExampleProvenance provenance) implements StepOutcome {
}
