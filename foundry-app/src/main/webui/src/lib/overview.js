// What the overview shows (PRD §19, Vue d'ensemble, E5.6), read from the
// HTTP resources: no figure is computed here that a resource does not give.

// Zone 5: the share of the open proposals' values set by algorithms and by
// AI, in whole percents, as the resource counts them (E1.8, E4.4); null
// without any value. A share above zero never rounds to 0 %, for the AI or
// the algorithms.
export function builtBy(summary) {
  if (!summary?.values) {
    return null;
  }
  const exact = (100 * (summary.aiValues ?? 0)) / summary.values;
  const ai = Math.min(Math.max(Math.round(exact), exact > 0 ? 1 : 0), exact < 100 ? 99 : 100);
  return { algorithms: 100 - ai, ai };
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
