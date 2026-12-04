package io.github.qa.foundry.domain.design;

/** The operation a written step calls and what it exchanges with it. */
public record WrittenCall(WrittenOperation operation, WrittenExchange exchange) {
}
