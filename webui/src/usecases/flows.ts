// Ported from foundry-app/src/main/webui/src/lib/flows.js by scripts/migration/svelte2react.mjs
import type { Correspondence } from '../ports/FoundryApi';
import type { Label } from './labels';
// What the Sources screen (zone 2) and the Contract vs traffic screen (zones 4
// and 5) show of the binding of each flow to its contract and of the primary
// and secondary source of each contract (PRD §19; E2.4), read from the HTTP
// resources: the page writes what Foundry returns, it never binds a flow
// itself.

// GET /api/contracts/sources: the primary and secondary source of each contract (the Sources screen reads it).
export type ArtifactSource = { source: string; artifact: string; key?: string };
export type ApiSources = {
  apiName: string;
  apiVersion: string;
  primary: ArtifactSource;
  secondary: ArtifactSource | null;
  comparison: string;
  operations: number;
};
export type ContractSources = { apis: ApiSources[] };

// GET /api/traffic/bindings, as far as the Sources screen reads it.
export type Bindings = {
  apis: {
    apiName: string;
    apiVersion: string;
    correspondences: Correspondence[];
    flows: { service: string; rule: string; exchanges: number }[];
    unlisted?: number;
  }[];
};

const SOURCE_NAMES: Record<string, string> = { microcks: 'Microcks', git: 'git' };

// « Microcks · Order API-1.3.yaml », « git · openapi.yaml ».
export function sourceText(source: ArtifactSource) {
  return `${SOURCE_NAMES[source.source] ?? source.source} · ${source.artifact}`;
}

// Zone 4: « In sync », « Differs from primary on 1 operation », « Not
// compared ».
export function comparisonText(label: Label, api: Pick<ApiSources, 'comparison' | 'operations'>) {
  if (api.comparison === 'differs') {
    return label(api.operations === 1 ? 'ui.flows.differs.one' : 'ui.flows.differs.many', api.operations);
  }
  return label(`ui.flows.comparison.${api.comparison}`);
}

// Zone 2: one correspondence of an API, « service.name = order-api »,
// « label foundry-service-name = orders-svc », « mappings.yaml: checkout-svc ».
export function correspondenceText(label: Label, correspondence: Correspondence) {
  return label(`ui.flows.rule.${correspondence.rule}`, correspondence.name);
}

// Zone 2: one row per API, its primary and secondary source beside the names
// that bind flows to it and the flows bound, joined by name and version.
export function contractRows(sources: ContractSources | null | undefined, bindings: Bindings | null | undefined) {
  const byApi = new Map((bindings?.apis ?? []).map(api => [`${api.apiName} ${api.apiVersion}`, api]));
  return (sources?.apis ?? []).map(api => {
    const bound = byApi.get(`${api.apiName} ${api.apiVersion}`);
    return {
      api: `${api.apiName} ${api.apiVersion}`,
      primary: api.primary,
      secondary: api.secondary,
      comparison: api.comparison,
      operations: api.operations,
      correspondences: distinct(bound?.correspondences ?? []),
      flows: bound?.flows ?? [],
      unlisted: bound?.unlisted ?? 0
    };
  });
}

// One correspondence per rule and name: two copies of a contract may give
// the same twice, and the page keys each by both.
function distinct(correspondences: Correspondence[]) {
  const seen = new Set<string>();
  return correspondences.filter(correspondence => {
    const key = `${correspondence.rule} ${correspondence.name}`;
    return !seen.has(key) && seen.add(key);
  });
}

// Zone 4: the APIs with a secondary source only.
export function secondarySources(sources: ContractSources | null | undefined) {
  return (sources?.apis ?? []).filter(api => api.secondary);
}

// Zone 5: the APIs a person may bind an unmatched flow to, her own and the
// common ones, as the bindings list them.
export function mappableApis(bindings: Bindings | null | undefined) {
  return (bindings?.apis ?? []).map(api => ({ name: api.apiName, version: api.apiVersion }));
}

// Zone 5, « Add mapping »: the entry to add to the section traffic of
// .foundry/mappings.yaml; Foundry never writes it itself.
export function mappingSnippet(service: string, api: { name: string; version: string }) {
  return [
    'traffic:',
    `  - service: ${JSON.stringify(service)}`,
    `    api: ${JSON.stringify(api.name)}`,
    `    version: ${JSON.stringify(api.version)}`
  ].join('\n');
}

// « orders-svc · 2 exchanges »: a flow bound to an API, with its exchanges.
export function boundFlowText(label: Label, flow: { service: string; exchanges: number }) {
  return label(flow.exchanges === 1 ? 'ui.flows.boundFlow.one' : 'ui.flows.boundFlow.many', flow.service, flow.exchanges);
}
