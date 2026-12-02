package io.github.qa.foundry.domain.proposal;

/**
 * The contract a proposal is designed from: its name or path and its content as
 * text. The checks of E1.10 read it; it is never delivered.
 */
public record SourceContract(String path, String content) {
}
