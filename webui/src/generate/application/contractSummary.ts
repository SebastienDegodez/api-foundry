import type { ContractOverview } from '../../shared/application/FoundryApi';
import type { Label } from '../../shared/application/labels';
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
