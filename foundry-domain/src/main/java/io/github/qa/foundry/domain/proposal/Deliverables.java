package io.github.qa.foundry.domain.proposal;

/**
 * The files a proposal delivers, with the coverage report of what its
 * submission could not cover (E1.2, E5.2).
 */
public record Deliverables(ProposedFiles files, CoverageReport report) {
}
