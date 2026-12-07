import type { ApiSources, ArtifactSource, TrafficBindings } from './foundry';
import type { Label } from './labels';
// What the Sources screen (zone 2) and the Contract vs traffic screen (zones 4
// and 5) both read of the binding of each flow to its contract and of the
// primary and secondary source of each contract (PRD §19; E2.4).

// GET /api/traffic/bindings, as far as the Sources and Contract vs traffic screens read it.
type BoundApi = TrafficBindings['apis'][number];
export type Bindings = { apis: (Pick<BoundApi, 'apiName' | 'apiVersion' | 'correspondences' | 'flows'> & Partial<Pick<BoundApi, 'unlisted'>>)[] };

const SOURCE_NAMES: Record<string, string> = { microcks: 'Microcks', git: 'git' };

// « Microcks · Order API-1.3.yaml », « git · openapi.yaml ».
export function sourceText(source: Pick<ArtifactSource, 'source' | 'artifact'>) {
  return `${SOURCE_NAMES[source.source] ?? source.source} · ${source.artifact}`;
}

// « Differs … », « In sync », « Not compared »: how the secondary source compares with the primary, the differing
// operations counted under the key given.
export function comparedText(label: Label, api: Pick<ApiSources, 'comparison' | 'operations'>, differs: string) {
  if (api.comparison === 'differs') {
    return label(`${differs}.${api.operations === 1 ? 'one' : 'many'}`, api.operations);
  }
  return label(`ui.flows.comparison.${api.comparison}`);
}
