package io.github.qa.foundry.domain.design;

/**
 * What a measure counted besides its findings: the calls that counted for the
 * contract, listed or not, and what it did not list (E2.18, §11 Données).
 */
public record CoverageTotals(int calls, CoverageOmissions omissions) {
}
