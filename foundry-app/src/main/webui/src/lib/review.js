// What the Review screen shows of a proposal (E5.1): its items numbered as the
// CLI numbers them (foundry review list), the filters by technique, the
// decision of each item with who took it and when, read from the journal
// (E1.13). No business rule here: the HTTP resources decide.

// Items keep the number of their place in the proposal: the number the CLI
// takes as --item, whatever filter is on.
export function numbered(items) {
  return items.map((item, index) => ({ ...item, number: index + 1 }));
}

export function itemKey(item) {
  return `${item.operation} ${item.itemName}`;
}

// The chips of zone 2: every item, then each technique with its count, in the
// order the proposal first shows it.
export function techniqueFilters(items) {
  const counts = new Map();
  items.forEach(item => counts.set(item.technique, (counts.get(item.technique) ?? 0) + 1));
  return [{ technique: null, count: items.length },
    ...[...counts].map(([technique, count]) => ({ technique, count }))];
}

export function shown(items, technique) {
  return technique ? items.filter(item => item.technique === technique) : items;
}

// The kinds of origin of an item's values (contract, dictionary, gherkin…),
// each once, in the order of its values.
export function originKinds(item) {
  return [...new Set(item.values.map(value => value.kind))];
}

// The last decision of each item in the journal, which lists the most recent
// first.
export function latestDecisions(entries) {
  const latest = new Map();
  entries.forEach(entry => {
    const key = `${entry.operation} ${entry.itemName}`;
    if (!latest.has(key)) {
      latest.set(key, entry);
    }
  });
  return latest;
}

// Whether a person corrected the item: one of its values comes from its
// reviewer.
export function corrected(item) {
  return item.values.some(value => value.kind === 'reviewer');
}

export function tally(items) {
  return {
    accepted: items.filter(item => item.decision === 'accepted').length,
    rejected: items.filter(item => item.decision === 'rejected').length,
    pending: items.filter(item => item.decision === 'pending').length
  };
}

// The time of a decision as the review shows it: hours and minutes on a
// 24-hour clock (10:42, as the mock-up), in the person's time zone.
export function clockTime(instant, language) {
  return new Date(instant).toLocaleTimeString(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
}
