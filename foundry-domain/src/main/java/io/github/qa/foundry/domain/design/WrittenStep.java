package io.github.qa.foundry.domain.design;

/** One step of an existing workflow: its {@code stepId} and what it calls. */
public record WrittenStep(String stepId, WrittenCall call) {
}
