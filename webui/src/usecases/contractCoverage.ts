// Ported from foundry-app/src/main/webui/src/lib/contractCoverage.js by scripts/migration/svelte2react.mjs
// The coverage of each contract by its traffic (E2.18), as the Contract vs
// traffic screen (zone 3) and the Overview (zone 6) show it: one row per
// finding, from GET /api/traffic/coverage. No figure is computed here that the
// resource does not give; an operation nobody called is never reported (E2.10).

// The rows the Overview shows at most, the others counted.
export const OVERVIEW_ROWS = 10;

import type { ApiCoverage, TrafficCoverage, UndocumentedOperation, UndocumentedParameter } from '../ports/FoundryApi';

export type Label = (key: string, ...parameters: unknown[]) => string;

export type CoverageRow =
  | ({ kind: 'undocumented'; api: string; apiName: string; apiVersion: string; operation: string } & UndocumentedOperation)
  | ({ kind: 'parameter'; api: string } & UndocumentedParameter)
  | { kind: 'unobserved'; api: string; operation: string; impact: string }
  | { kind: 'silent'; api: string; operation: string };

const UNMEASURED = 'unmeasured';
const UNREAD_CALL = 'unread-call';

function apiName(api: Pick<ApiCoverage, 'apiName' | 'apiVersion'>) {
  return `${api.apiName} ${api.apiVersion}`;
}

function unmeasured(api: ApiCoverage) {
  return api.omitted.some((omitted) => omitted.kind === UNMEASURED);
}

function unread(api: ApiCoverage) {
  return api.omitted.some((omitted) => omitted.kind === UNREAD_CALL);
}

// The rows of every contract: its undocumented operations, then its
// undocumented parameters, then the operations nobody called. A contract no
// call counted for shows one row, no traffic observed, never one per
// operation, unless calls came that could not be read: their omission says so,
// and no traffic is never claimed; compact, as the Overview shows it, it shows
// none. A contract that could not be measured shows none: its omission says so.
export function coverageRows(coverage: Partial<TrafficCoverage> | null | undefined, compact = false): CoverageRow[] {
  return (coverage?.apis ?? []).filter(api => !unmeasured(api)).flatMap((api): CoverageRow[] => {
    const name = apiName(api);
    if (api.calls === 0) {
      return compact || unread(api) ? [] : [{ kind: 'silent' as const, api: name, operation: '' }];
    }
    return [
      ...api.undocumented.map(operation => ({ kind: 'undocumented' as const, api: name, apiName: api.apiName,
        apiVersion: api.apiVersion, operation: `${operation.method} ${operation.pattern}`, ...operation })),
      ...api.parameters.map(parameter => ({ kind: 'parameter' as const, api: name, ...parameter })),
      ...api.unobserved.map(unobserved => ({ kind: 'unobserved' as const, api: name, ...unobserved }))
    ];
  });
}

// The rows shown and how many more there are: all of them on the Contract vs
// traffic screen, the first OVERVIEW_ROWS on the Overview.
export function shownRows(coverage: Partial<TrafficCoverage> | null | undefined, compact = false) {
  const rows = coverageRows(coverage, compact);
  const shown = compact ? rows.slice(0, OVERVIEW_ROWS) : rows;
  return { rows: shown, more: rows.length - shown.length };
}

// How long the observed traffic covers, in whole days, else whole hours, else
// less than an hour: never longer than what was observed.
export function windowText(label: Label, coverage: Partial<TrafficCoverage> | null | undefined) {
  const days = coverage?.windowDays ?? 0;
  const hours = coverage?.windowHours ?? 0;
  if (days > 0) {
    return label(days === 1 ? 'ui.coverage.traffic.window.day' : 'ui.coverage.traffic.window.days', days);
  }
  if (hours > 0) {
    return label(hours === 1 ? 'ui.coverage.traffic.window.hour' : 'ui.coverage.traffic.window.hours', hours);
  }
  return label('ui.coverage.traffic.window.recent');
}

// What a row says, in the person's language.
export function findingText(label: Label, row: CoverageRow, coverage: Partial<TrafficCoverage> | null | undefined) {
  if (row.kind === 'undocumented') {
    return row.calls === 1 ? label('ui.coverage.traffic.operation.one')
      : label('ui.coverage.traffic.operation.many', row.calls);
  }
  if (row.kind === 'parameter') {
    return label(row.of === 1 ? 'ui.coverage.traffic.parameter.one' : 'ui.coverage.traffic.parameter.many',
      row.name, row.calls, row.of);
  }
  if (row.kind === 'silent') {
    return label('ui.coverage.traffic.silent', windowText(label, coverage));
  }
  return label('ui.coverage.traffic.unobserved', windowText(label, coverage));
}

export function impactText(label: Label, row: CoverageRow) {
  return label(row.kind === 'unobserved' || row.kind === 'silent' ? 'ui.coverage.traffic.notReported'
    : 'ui.coverage.traffic.nonBreaking');
}

// What was not listed, one line per kind and API, singular or plural, the API
// named; compact, only for the contracts it shows rows of, could not measure or
// could not read calls of. Then the contracts past those measured, counted.
export function omittedLines(label: Label, coverage: Partial<TrafficCoverage> | null | undefined, compact = false) {
  const lines = (coverage?.apis ?? []).filter(api => !compact || api.calls > 0 || unmeasured(api) || unread(api))
    .flatMap(api => api.omitted.map(omitted => ({
      key: `${apiName(api)} ${omitted.kind}`,
      text: label(`ui.coverage.traffic.omitted.${omitted.kind}.${omitted.count === 1 ? 'one' : 'many'}`,
        omitted.count, apiName(api))
    })));
  const left = coverage?.apisLeftOut ?? 0;
  return left > 0 ? [...lines, { key: 'apis-left-out',
    text: label(left === 1 ? 'ui.coverage.traffic.apisLeftOut.one' : 'ui.coverage.traffic.apisLeftOut.many', left) }]
    : lines;
}

// The OpenAPI path item to add for an undocumented operation: its path
// parameters, each a required string, and the response status most of its
// calls got. Every name and path is written as a JSON string, which YAML reads
// as written. Foundry never writes it.
export function additionSnippet(row: Pick<UndocumentedOperation, 'method' | 'pattern' | 'parameters' | 'response'>) {
  const lines = ['paths:', `  ${JSON.stringify(row.pattern)}:`, `    ${row.method.toLowerCase()}:`];
  if (row.parameters.length > 0) {
    lines.push('      parameters:');
    row.parameters.forEach(name => lines.push(`        - name: ${JSON.stringify(name)}`, '          in: path',
      '          required: true', '          schema:', '            type: string'));
  }
  lines.push('      responses:', `        ${JSON.stringify(row.response ?? '200')}:`,
    '          description: Observed response');
  return lines.join('\n');
}
