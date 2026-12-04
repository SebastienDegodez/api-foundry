package io.github.qa.foundry.domain.design;

/**
 * A step no workflow can hold: its flag and what the flag names (an operation,
 * a field, a parameter), possibly empty.
 */
public record FlaggedStep(StepFlag flag, String detail) implements StepVerdict, StepOutcome {
}
