package io.github.qa.foundry.domain.teamcontext;

/**
 * A learned value proposed for promotion (E4.2), with the number of times the
 * team confirmed it.
 */
public record MemoryProposal(LearnedValue value, Confirmations confirmations) {
}
