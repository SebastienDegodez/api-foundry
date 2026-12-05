// Ported from foundry-app/src/main/webui/src/lib/divergences.js by scripts/migration/svelte2react.mjs
import type { ApiDivergences, DeclaredField, FieldDivergence, FieldDivergenceList, OperationDivergences } from '../ports/FoundryApi';
import type { Label } from './labels';
// What the Contract vs traffic screen (zones 2 and 3) and the divergence detail
// (zones 1 to 4) show of the field-level divergences between each contract and
// its traffic (PRD §19; E2.9, E2.11), read from the HTTP resource: the page
// writes what Foundry found, the rule that classified it and the evidence; it
// never judges a divergence itself, and gives no score (principle 7).

export const FILTERS = ['all', 'breaking', 'non-breaking'] as const;
export type Filter = (typeof FILTERS)[number];
type List = Pick<FieldDivergenceList, 'apis'> | null | undefined;

const REQUEST = 'request';
const BREAKING = 'breaking';

// One row per divergence, in the order Foundry lists them: API by API,
// operation by operation, the first to appear first.
export type DivergenceRow = {
  key: string;
  api: string;
  apiName: string;
  apiVersion: string;
  operation: string;
  unreadCalls: number;
  divergence: FieldDivergence;
};

export function divergenceRows(list: List): DivergenceRow[] {
  return (list?.apis ?? []).flatMap((api: ApiDivergences) => api.operations.flatMap((operation: OperationDivergences) => operation.divergences.map(
    (divergence, index): DivergenceRow => ({
      key: `${api.apiName} ${api.apiVersion} ${operation.operation} ${index}`,
      api: `${api.apiName} ${api.apiVersion}`,
      apiName: api.apiName,
      apiVersion: api.apiVersion,
      operation: operation.operation,
      unreadCalls: operation.unreadCalls ?? 0,
      divergence
    }))));
}

// Zone 2: the count of each filter.
export function filterCounts(rows: DivergenceRow[]): Record<Filter, number> {
  return Object.fromEntries(FILTERS.map(filter => [filter, filtered(rows, filter).length])) as Record<Filter, number>;
}

export function filtered(rows: DivergenceRow[], filter: Filter): DivergenceRow[] {
  return rows.filter(row => filter === 'all' || row.divergence.impact === filter);
}

// The operations Foundry lists, with their API, for the detail.
export type Operation = OperationDivergences & {
  key: string;
  api: string;
  apiName: string;
  apiVersion: string;
  source: string;
};

export function operations(list: List): Operation[] {
  return (list?.apis ?? []).flatMap((api: ApiDivergences) => api.operations.map((operation): Operation => ({
    key: `${api.apiName} ${api.apiVersion} ${operation.operation}`,
    api: `${api.apiName} ${api.apiVersion}`,
    apiName: api.apiName,
    apiVersion: api.apiVersion,
    source: api.source,
    ...operation
  })));
}

// « request · customer.email », « 201 · header x-request-id », « 202 ».
export function placeText(divergence: Pick<FieldDivergence, 'part' | 'location' | 'field'>) {
  if (divergence.location === 'status') {
    return divergence.part;
  }
  const field = divergence.location === 'body' ? divergence.field : `${divergence.location} ${divergence.field}`;
  return `${divergence.part} · ${field}`;
}

// The field a divergence names, its status when it is about the status.
export function fieldOf(divergence: Pick<FieldDivergence, 'part' | 'field'>) {
  return divergence.field || divergence.part;
}

// A value as Foundry names it, JSON: a string without its quotes.
export function valueText(json: string) {
  try {
    const value = JSON.parse(json);
    return typeof value === 'string' ? value : json;
  } catch {
    return json;
  }
}

// Zone 3: « customer.email absent in 37 of 40 calls », « status returns
// SHIPPED, not in the enum ».
export function findingText(label: Label, divergence: Pick<FieldDivergence, 'part' | 'field' | 'rule' | 'calls' | 'of' | 'values'>) {
  const first = (divergence.values ?? [])[0];
  if (divergence.rule === 'value-outside-enum' && first) {
    return label('ui.divergence.finding.enum-value', fieldOf(divergence), valueText(first.value));
  }
  return label(`ui.divergence.finding.${divergence.rule}`, fieldOf(divergence), divergence.calls, divergence.of);
}

// « ✕ Breaking », « ✕ Breaking for clients » for a response, « ! Non-breaking ».
export function impactText(label: Label, divergence: Pick<FieldDivergence, 'part' | 'impact'>) {
  if (divergence.impact !== BREAKING) {
    return label('ui.divergence.impact.non-breaking');
  }
  return label(divergence.part === REQUEST ? 'ui.divergence.impact.breaking' : 'ui.divergence.impact.breaking-clients');
}

export function operationImpactText(label: Label, operation: Pick<OperationDivergences, 'impact'>) {
  return label(operation.impact === BREAKING ? 'ui.divergence.impact.breaking' : 'ui.divergence.impact.non-breaking');
}

export function levelText(label: Label, divergence: Pick<FieldDivergence, 'level'>) {
  return label(`ui.divergence.level.${divergence.level}`);
}

// What the contract declares of the field: « required, string (email) »,
// « enum PENDING, PAID », « not declared ».
export function declaredText(label: Label, declared: DeclaredField | null | undefined) {
  if (!declared) {
    return label('ui.divergence.declared.none');
  }
  const parts = declared.required ? [label('ui.divergence.declared.required')] : [];
  if (declared.enumeration.length > 0) {
    parts.push(label('ui.divergence.declared.enum', declared.enumeration.map(valueText).join(', ')));
  } else if (declared.type) {
    parts.push(declared.format ? `${declared.type} (${declared.format})` : declared.type);
  }
  return parts.length > 0 ? parts.join(', ') : label('ui.divergence.declared.any');
}

// What the traffic shows: « absent in 37 of 40 calls », « present in 40 of 40
// calls », « also SHIPPED in 12 calls ».
export function observedText(label: Label, divergence: Pick<FieldDivergence, 'rule' | 'calls' | 'of' | 'values' | 'otherValues' | 'withheldValues'>) {
  const named = divergence.values ?? [];
  if (named.length === 0) {
    return [label(`ui.divergence.observed.${divergence.rule}`, divergence.calls, divergence.of),
      ...unnamedTexts(label, divergence)].join(' · ');
  }
  return [label('ui.divergence.observed.values',
    named.map(value => label('ui.divergence.observed.value', valueText(value.value), value.calls)).join(', ')),
  ...unnamedTexts(label, divergence)].join(' · ');
}

function unnamedTexts(label: Label, divergence: Pick<FieldDivergence, 'otherValues' | 'withheldValues'>) {
  return [
    divergence.otherValues > 0 ? label('ui.divergence.observed.others', divergence.otherValues) : null,
    divergence.withheldValues > 0 ? label('ui.divergence.observed.withheld', divergence.withheldValues) : null
  ].filter((text): text is string => text !== null);
}

// A trace id, short: « 4bf92f35…0e4736 ».
export function traceText(trace: string) {
  return trace.length > 14 ? `${trace.slice(0, 8)}…${trace.slice(-6)}` : trace;
}
