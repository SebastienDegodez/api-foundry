// The coverage of a proposal (E5.2), as GET /api/proposals/{id}/coverage
// answers it: the page only lays the figures out, it computes none of them.

export function coveragePath(proposalId) {
  return `/api/proposals/${encodeURIComponent(proposalId)}/coverage`;
}

// The share of a bar, between 0 and 1; an empty total fills nothing.
export function share(covered, total) {
  return total > 0 ? Math.min(covered / total, 1) : 0;
}

// The rows of zone 7 (PRD §19, Vue d'ensemble): one per technique, in the
// answer's order, each with the contract's operations as its total.
export function techniqueRows(coverage) {
  return coverage.techniques.map(row => ({
    technique: row.technique,
    covered: row.covered,
    total: coverage.operationCount,
    share: share(row.covered, coverage.operationCount)
  }));
}
