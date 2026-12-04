package io.github.qa.foundry.domain.design;

/** What an operation answers when it succeeds, and its named examples. */
public record OperationBehaviour(OperationAnswer answer, NamedExamples examples) {
}
