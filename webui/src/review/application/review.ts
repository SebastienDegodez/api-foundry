import type { AutomaticMerge, Confidence, DecisionEntry, ItemKey, ReviewedProposal } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';

// What each function reads of an item: the screen's items are the proposal's, numbered.
type Valued = { values: { kind: string }[] };
type Path = { path: string };
const NOT_ASKED = 'FieldsNotAsked';
// What the Review screen shows of a proposal (E5.1): its items numbered as the
// CLI numbers them (foundry review list), the filters by technique, the
// decision of each item with who took it and when, read from the journal
// (E1.13). No business rule here: the HTTP resources decide.

// Items keep the number of their place in the proposal: the number the CLI
// takes as --item, whatever filter is on.
export function numbered<T>(items: T[]): (T & { number: number })[] {
  return items.map((item, index) => ({ ...item, number: index + 1 }));
}

export function itemKey(item: ItemKey): string {
  return `${item.operation} ${item.itemName}`;
}

// Where a long operation or scenario reference may wrap in a narrow column: before each slash, after each dot and
// colon, never inside a word.
export function wrapPoints(text: string): string[] {
  return text.split(/(?=\/)|(?<=[.:])/);
}

// The chips of zone 2: every item, then each technique with its count, in the
// order the proposal first shows it.
export type TechniqueFilter = { technique: string | null; count: number };

export function techniqueFilters(items: { technique: string }[]): TechniqueFilter[] {
  const counts = new Map<string, number>();
  items.forEach(item => counts.set(item.technique, (counts.get(item.technique) ?? 0) + 1));
  return [{ technique: null, count: items.length },
    ...[...counts].map(([technique, count]) => ({ technique, count }))];
}

export function shown<T extends { technique: string }>(items: T[], technique: string | null): T[] {
  return technique ? items.filter(item => item.technique === technique) : items;
}

// The order of the value sources (PRD E1.8: contract, Gherkin, dictionary,
// memory, generators, AI), then the Microcks expressions written for fields
// traffic saw change (E2.14), what a technique set, what an existing Arazzo
// workflow states (E3.8) and what a person corrected; a kind the screen does
// not know comes last.
const ORIGIN_ORDER = ['contract', 'gherkin', 'dictionary', 'dispatch', 'memory', 'generator', 'ai', 'expression',
  'technique', 'arazzo', 'reviewer', 'traffic', 'masked'];

// The kinds of origin of an item's values, each once, always in the same order
// so that two rows read alike.
export function originKinds(item: Valued): string[] {
  const rank = (kind: string) => (ORIGIN_ORDER.includes(kind) ? ORIGIN_ORDER.indexOf(kind) : ORIGIN_ORDER.length);
  return [...new Set(item.values.map(value => value.kind))].sort((first, second) => rank(first) - rank(second));
}

// The calls a traffic item stands for, as the « Traced from » column reads
// them (2 calls, 1 call), empty for an item traffic did not give (E2.16).
export function observedCallsText(label: Label, item: { observedCalls?: number | null }): string {
  if (!item.observedCalls) {
    return '';
  }
  return label(item.observedCalls === 1 ? 'ui.review.observedCalls.one' : 'ui.review.observedCalls.many',
    item.observedCalls);
}

// The fields of an item whose observed value the contract does not allow
// (notes OutsideContract), by their last name: amount for response.body.amount.
export function outsideContractFields(item: { notes?: (Path & { reason: string })[] }): string[] {
  return [...new Set((item.notes ?? []).filter(note => note.reason === 'OutsideContract')
    .map(note => fieldOf(note.path)))];
}

// The fields the query of an example of GraphQL did not ask for (notes
// FieldsNotAsked), from the answer of the operation: policy.holder for
// response.body.data.claim.policy.holder.
export function fieldsNotAsked(item: { notes?: (Path & { reason: string })[] }): string[] {
  return (item.notes ?? []).filter(note => note.reason === NOT_ASKED)
    .map(note => note.path.replace(/^response\.body\.data\.[^.]+\./, ''));
}

// The notes said one by one, each about its field.
export function notesOfOneField<Note extends { reason: string }>(notes: Note[]): Note[] {
  return notes.filter(note => note.reason !== NOT_ASKED);
}

// The last name of a path: price for request.body.price, name for
// response.body[0].name.
export function fieldOf(path: string): string {
  return (path.split('.').pop() ?? path).replace(/\[\d+]$/, '');
}

// The class an item stands for, under its technique (zone 3): the values its
// technique set (price = 0.01), and the status it expects when it is not a
// success (→ 404).
export function techniqueSubtitle(item: { values: (Path & { kind: string; value: string })[] }, status?: string | null): string {
  const set = [...new Set(item.values.filter(value => value.kind === 'technique')
    .map(value => `${fieldOf(value.path)} = ${value.value}`))];
  const failure = status && !String(status).startsWith('2') ? [`→ ${status}`] : [];
  return [...set, ...failure].join(' ');
}

// What the team's rule of automatic merge journals on every item of a merged
// pull request (E4.3): it decides nothing on the item, so the item still reads
// the decision taken before.
// The entries of a delivery, which decide no item: the merge by the team's
// rule (E4.3) and the opening of the pull request by a person (E1.5).
const MERGE_ENTRIES = ['automatically_merged', 'automatic_merge_stopped', 'pull_request_opened'];

// The last decision of each item in the journal, which lists the most recent
// first; the entries of an automatic merge are no decision on the item.
export function latestDecisions(entries: DecisionEntry[]): Map<string, DecisionEntry> {
  const latest = new Map<string, DecisionEntry>();
  entries.filter(entry => !MERGE_ENTRIES.includes(entry.decision)).forEach(entry => {
    const key = `${entry.operation} ${entry.itemName}`;
    if (!latest.has(key)) {
      latest.set(key, entry);
    }
  });
  return latest;
}

// Whether a person corrected the item: one of its values comes from its
// reviewer.
export function corrected(item: Valued): boolean {
  return item.values.some(value => value.kind === 'reviewer');
}

// The short reasons of zone 5: the fields of the item's values grouped by
// the kind of their origin, each field once, kinds in the order of the value
// sources (name, price from dictionary).
export function valuesByOrigin(item: { values: (Path & { kind: string })[] }): { kind: string; fields: string[] }[] {
  return originKinds(item).map(kind => ({
    kind,
    fields: [...new Set(item.values.filter(value => value.kind === kind).map(value => fieldOf(value.path)))]
  }));
}

// Zone 1: the team's rule of automatic acceptance (E4.3): on from its
// threshold, paused while the threshold is not valid, off otherwise.
export function automaticAcceptance(proposal: Pick<ReviewedProposal, 'automaticAcceptance' | 'thresholdInvalid'> | null | undefined): 'on' | 'paused' | 'off' {
  if (!proposal?.automaticAcceptance) {
    return 'off';
  }
  return proposal.thresholdInvalid ? 'paused' : 'on';
}

// Zone 1: whether the team lets Foundry merge on the forge the pull request of
// a proposal its rule accepted whole (E4.3), as GET .../automatic-merge says.
export function automaticMerge(merge: Partial<AutomaticMerge> | null | undefined): 'on' | 'off' {
  return merge?.allowed ? 'on' : 'off';
}

// Under the header: where the automatic merge of this proposal's pull request
// stands, as a label key and its parameters; none before Foundry took it.
export type MergeLine = { state: string; key: string; parameters: string[] };

export function automaticMergeLine(merge: Partial<AutomaticMerge> | null | undefined): MergeLine | null {
  if (!merge?.state || merge.state === 'none') {
    return null;
  }
  if (merge.state === 'stopped') {
    return { state: 'stopped', key: 'ui.review.autoMerge.stopped',
      parameters: [`ui.review.autoMerge.cause.${merge.cause}`, merge.detail ?? ''] };
  }
  return { state: merge.state, key: `ui.review.autoMerge.${merge.state}`,
    parameters: [merge.address ?? '', (merge.detail ?? '').slice(0, 7)] };
}

// The time of a decision as the review shows it: hours and minutes on a
// 24-hour clock (10:42, as the mock-up), in the person's time zone.
export function clockTime(instant: string, language: string): string {
  return new Date(instant).toLocaleTimeString(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
}

// The confidence score of an item (E4.3, E4.6) as Foundry computes it: its
// score (null without traced value), whether it is below the team's threshold,
// and the share of each origin; none for a Foundry that gives no score.
export function confidenceOf(item: { confidence?: Confidence | null }): Confidence {
  return item.confidence ?? { score: null, belowThreshold: false, shares: [] };
}
