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

// The order of the value sources (PRD E1.8: contract, Gherkin, dictionary,
// memory, generators, AI), then the Microcks expressions written for fields
// traffic saw change (E2.14), what a technique set and what a person
// corrected; a kind the screen does not know comes last.
const ORIGIN_ORDER = ['contract', 'gherkin', 'dictionary', 'dispatch', 'memory', 'generator', 'ai', 'expression',
  'technique', 'reviewer'];

// The kinds of origin of an item's values, each once, always in the same order
// so that two rows read alike.
export function originKinds(item) {
  const rank = kind => (ORIGIN_ORDER.includes(kind) ? ORIGIN_ORDER.indexOf(kind) : ORIGIN_ORDER.length);
  return [...new Set(item.values.map(value => value.kind))].sort((first, second) => rank(first) - rank(second));
}

// The calls a traffic item stands for, as the « Traced from » column reads
// them (2 calls, 1 call), empty for an item traffic did not give (E2.16).
export function observedCallsText(label, item) {
  if (!item.observedCalls) {
    return '';
  }
  return label(item.observedCalls === 1 ? 'ui.review.observedCalls.one' : 'ui.review.observedCalls.many',
    item.observedCalls);
}

// The fields of an item whose observed value the contract does not allow
// (notes OutsideContract), by their last name: amount for response.body.amount.
export function outsideContractFields(item) {
  return [...new Set((item.notes ?? []).filter(note => note.reason === 'OutsideContract')
    .map(note => fieldOf(note.path)))];
}

// The last name of a path: price for request.body.price, name for
// response.body[0].name.
export function fieldOf(path) {
  return path.split('.').pop().replace(/\[\d+]$/, '');
}

// The class an item stands for, under its technique (zone 3): the values its
// technique set (price = 0.01), and the status it expects when it is not a
// success (→ 404).
export function techniqueSubtitle(item, status) {
  const set = [...new Set(item.values.filter(value => value.kind === 'technique')
    .map(value => `${fieldOf(value.path)} = ${value.value}`))];
  const failure = status && !String(status).startsWith('2') ? [`→ ${status}`] : [];
  return [...set, ...failure].join(' ');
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

// The short reasons of zone 5: the fields of the item's values grouped by
// the kind of their origin, each field once, kinds in the order of the value
// sources (name, price from dictionary).
export function valuesByOrigin(item) {
  return originKinds(item).map(kind => ({
    kind,
    fields: [...new Set(item.values.filter(value => value.kind === kind).map(value => fieldOf(value.path)))]
  }));
}

// The time of a decision as the review shows it: hours and minutes on a
// 24-hour clock (10:42, as the mock-up), in the person's time zone.
export function clockTime(instant, language) {
  return new Date(instant).toLocaleTimeString(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
}
