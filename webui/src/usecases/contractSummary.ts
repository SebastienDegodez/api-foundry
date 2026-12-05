// Ported from foundry-app/src/main/webui/src/lib/contractSummary.js by scripts/migration/svelte2react.mjs
import type { ContractOverview } from '../ports/FoundryApi';
import type { Label } from './labels';
// Zone 4 of Generate: the contract read, with its operations counted in the
// language of the page (« Claims API 0.9: 1 operation »).
export function contractSummary(label: Label, contract: ContractOverview | null) {
  if (!contract) {
    return '';
  }
  const count = contract.operations.length;
  return label(count === 1 ? 'ui.generate.contract.one' : 'ui.generate.contract.many',
    contract.apiName, contract.apiVersion, count);
}
