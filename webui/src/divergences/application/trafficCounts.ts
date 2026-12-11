import type { DivergenceCount, FieldCount, OperationCounts, TrafficCounts } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { impactText, placeText } from './divergences';
// What the Contract vs traffic screen shows of the counts of the traffic every replica kept, summed (FR-102, FR-103,
// NFR-02): for each operation of each contract, its calls, the calls each declared field appears in and the calls of each
// divergence, breaking or not; « no traffic observed » for an operation nobody called, never 0 divergence nor an alert
// (E2.10). Names and numbers only: Foundry keeps no value of the traffic.

const OBSERVED = 'observed';

export type CountRow = {
  key: string;
  api: string;
  operation: string;
  observed: boolean;
  calls: string;
  fields: { key: string; text: string }[];
  divergences: { key: string; kind: string; impact: string; text: string }[];
  totals: string | null;
};

// One row per operation, API by API, in the order Foundry gives them.
export function countRows(label: Label, counts: Pick<TrafficCounts, 'apis'> | null | undefined): CountRow[] {
  return (counts?.apis ?? []).flatMap(api => api.operations.map(operation => row(label, `${api.apiName} ${api.apiVersion}`, operation)));
}

// When the counts were summed, in UTC to the minute: « 2026-12-09 10:28 UTC ».
export function summedText(countedAt: string) {
  return `${new Date(countedAt).toISOString().slice(0, 16).replace('T', ' ')} UTC`;
}

function row(label: Label, api: string, operation: OperationCounts): CountRow {
  const observed = operation.traffic === OBSERVED && operation.calls !== null;
  return {
    key: `${api} ${operation.operation}`,
    api,
    operation: operation.operation,
    observed,
    calls: observed ? plural(label, 'ui.counts.calls', operation.calls ?? 0) : label('ui.counts.noTraffic'),
    fields: observed ? operation.fields.map(field => ({ key: `${field.part} ${field.field}`, text: fieldText(label, field) })) : [],
    divergences: observed ? operation.divergences.map(divergence => ({
      key: `${divergence.part} ${divergence.location} ${divergence.field} ${divergence.rule}`,
      kind: divergence.impact,
      impact: impactText(label, divergence),
      text: divergenceText(label, divergence)
    })) : [],
    totals: observed ? totalsText(label, operation.breaking ?? 0, operation.nonBreaking ?? 0) : null
  };
}

function fieldText(label: Label, field: FieldCount) {
  const place = placeText({ part: field.part, location: 'body', field: field.field });
  const named = field.part === 'request' ? field.field : place;
  return field.calls === 1 ? label('ui.counts.field.one', named) : label('ui.counts.field.many', named, field.calls);
}

function divergenceText(label: Label, divergence: DivergenceCount) {
  return divergence.calls === 1
    ? label('ui.counts.divergence.one', placeText(divergence), divergence.rule)
    : label('ui.counts.divergence.many', placeText(divergence), divergence.rule, divergence.calls);
}

// « 1 breaking, 2 non-breaking », as Foundry counts them: only the classes some divergence has, none without divergence.
function totalsText(label: Label, breaking: number, nonBreaking: number) {
  const totals = [
    breaking > 0 ? plural(label, 'ui.counts.breaking', breaking) : null,
    nonBreaking > 0 ? plural(label, 'ui.counts.nonBreaking', nonBreaking) : null
  ].filter(text => text !== null);
  return totals.length > 0 ? totals.join(', ') : null;
}

function plural(label: Label, key: string, count: number) {
  return count === 1 ? label(`${key}.one`) : label(`${key}.many`, count);
}
