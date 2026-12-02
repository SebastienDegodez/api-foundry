package io.github.qa.foundry.domain.design;

/**
 * The ranks of the value resolution of PRD §9, in their order: for each field,
 * the first rank that gives a value wins (E1.8). {@code TECHNIQUE} comes before
 * them all: the value a technique sets on the field it varies is not resolved,
 * it is the example's reason to exist (E1.2, E1.12).
 */
public enum ValueRank {
   TECHNIQUE, CONTRACT, GHERKIN, DICTIONARY, MEMORY, GENERATORS, AI
}
