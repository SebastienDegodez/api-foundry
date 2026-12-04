package io.github.qa.foundry.domain.design;

/** A step grounded in the contract, or flagged with the reason it is not. */
public sealed interface StepVerdict permits GroundedStep, FlaggedStep {
}
