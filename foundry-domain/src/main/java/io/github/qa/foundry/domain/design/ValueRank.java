package io.github.qa.foundry.domain.design;

/**
 * The ranks of the value resolution of PRD §9, in their order: for each field,
 * the first rank that gives a value wins (E1.8).
 */
public enum ValueRank {
   CONTRACT, GHERKIN, DICTIONARY, MEMORY, GENERATORS, AI
}
