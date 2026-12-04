package io.github.qa.foundry.domain.design;

/** The coverage of one contract by its calls and what it did not list. */
public record CoverageReport(CoverageFindings findings, CoverageOmissions omissions) {
}
