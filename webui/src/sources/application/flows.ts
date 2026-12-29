import type { ApiSources, ContractSources, Correspondence } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { comparedText, type Bindings } from '../../shared/kernel/flows';
// What the Sources screen (zone 2) shows of the binding of each flow to its
// contract and of the primary and secondary source of each contract (PRD §19;
// E2.4), read from the HTTP resources: the page writes what Foundry returns, it
// never binds a flow itself.

// Zone 4: « In sync », « Differs from primary on 1 operation », « Not
// compared ».
export function comparisonText(label: Label, api: Pick<ApiSources, 'comparison' | 'operations'>) {
  return comparedText(label, api, 'ui.flows.differs');
}

// Zone 2: one correspondence of an API, « service.name = order-api »,
// « label foundry-service-name = orders-svc », « label
// foundry-service-host = orders.local (required) », « mappings.yaml: checkout-svc ».
export function correspondenceText(label: Label, correspondence: Correspondence) {
  return label(`ui.flows.rule.${correspondence.rule}`, correspondence.name);
}

// Zone 2: one row per API, its primary and secondary source beside the names
// that bind flows to it and the flows bound, joined by name and version.
export function contractRows(sources: Pick<ContractSources, 'apis'> | null | undefined, bindings: Bindings | null | undefined) {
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

// « orders-svc · 2 exchanges »: a flow bound to an API, with its exchanges.
export function boundFlowText(label: Label, flow: { service: string; exchanges: number }) {
  return label(flow.exchanges === 1 ? 'ui.flows.boundFlow.one' : 'ui.flows.boundFlow.many', flow.service, flow.exchanges);
}
