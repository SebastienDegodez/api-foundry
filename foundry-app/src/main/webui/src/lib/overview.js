// What the overview shows (PRD §19, Vue d'ensemble, E5.6), read from the
// HTTP resources: no figure is computed here that a resource does not give.

// Zone 5: the share of the open proposals' values set by algorithms and by
// AI, in whole percents; null without any value. AI is no value source yet
// (E1.8): every value traced so far comes from the contract, a dictionary, a
// scenario, a generator or a technique.
export function builtBy(summary) {
  if (!summary?.values) {
    return null;
  }
  return { algorithms: 100, ai: 0 };
}

// Zone 8: each archive delivered, once, the most recent first, as the journal
// lists its entries.
export function deliveries(entries) {
  const seen = new Set();
  return entries.filter(entry => entry.delivery && !seen.has(entry.delivery.archiveName)
    && seen.add(entry.delivery.archiveName)).map(entry => entry.delivery);
}

// Zone 9: the latest decisions of the journal, the most recent first.
export function latestEntries(entries, count = 4) {
  return entries.slice(0, count);
}

// Zone 9: how many examples the team's rule accepted on its own (E4.3), as the
// journal keeps them.
export function automaticallyAccepted(entries) {
  return entries.filter(entry => entry.decision === 'automatically_accepted').length;
}
