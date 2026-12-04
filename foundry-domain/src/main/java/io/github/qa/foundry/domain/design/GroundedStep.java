package io.github.qa.foundry.domain.design;

/** A step grounded in the contract: what it calls and how it is wired. */
public record GroundedStep(StepCall call, StepWiring wiring) implements StepVerdict {
}
