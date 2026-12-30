import type { ApiSources, ContractSources } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { comparedText, type Bindings } from '../../shared/kernel/flows';
// What the tab « Traffic coverage » of Quality (zones 4 and 5) shows of the primary and
// secondary source of each contract and of the flows no contract binds (PRD
// §19; E2.4), read from the HTTP resources: the page writes what Foundry
// returns, it never binds a flow itself.

// The column « Differs from primary on » of Contract vs traffic, zone 4: « 2 operations », « In sync », « Not compared ».
export function differingText(label: Label, api: Pick<ApiSources, 'comparison' | 'operations'>) {
  return comparedText(label, api, 'ui.divergences.secondary.operations');
}

// Zone 4: the APIs with a secondary source only.
export function secondarySources(sources: Pick<ContractSources, 'apis'> | null | undefined) {
  return (sources?.apis ?? []).filter(api => api.secondary);
}

// Zone 5: the APIs a person may bind an unmatched flow to, those of their team,
// as the bindings list them.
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
