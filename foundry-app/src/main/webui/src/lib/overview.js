// What the overview shows (PRD §19, Vue d'ensemble, E5.6), read from the
// HTTP resources: no figure is computed here that a resource does not give.

// Zone 5: the share of the open proposal's values set by algorithms and by AI
// (value origin kind « ai »), in whole percents; null without any value.
export function builtBy(items) {
  const kinds = items.flatMap(item => item.values ?? []).map(value => value.kind);
  if (kinds.length === 0) {
    return null;
  }
  const ai = Math.round((100 * kinds.filter(kind => kind === 'ai').length) / kinds.length);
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
