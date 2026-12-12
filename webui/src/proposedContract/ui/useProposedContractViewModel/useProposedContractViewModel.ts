// The ViewModel of the page of the proposed contract of an API without contract (EP-001-S15, FR-107, NFR-02), standalone
// only: marked « proposé · non vérifié », its version, its team, the dated review (« en revue depuis le 2026-12-04 »,
// « accepté le … », « rejeté le … ») and its shape (each operation, its fields, their place, whether they are required
// and their types), never a value of the traffic, the reason of a decision nor who decided, which Foundry does not send.
// Read only. A refusal is shown by the shell; an answer is dropped when it is no longer the one asked for (another API, a
// new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ProposedApiContract } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { ProposedContractGateway } from '../../application/ProposedContractGateway';
import { contractFacts, operationBlocks, type ProposedContractFacts, type ProposedOperationBlock } from '../../application/proposedContract';

export type ProposedContractViewModelInput = {
  api: ProposedContractGateway;
  // The name of the API whose proposed contract is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the catalogue.
  onBack: () => void;
};

export type ProposedContractViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  name: string;
  // Once the page is read and the catalogue holds the API without contract.
  facts: ProposedContractFacts | null;
  operations: ProposedOperationBlock[] | null;
  // When the page is read and the catalogue holds no proposed contract for this name.
  empty: string | null;
  back: () => void;
};

export function useProposedContractViewModel({ api, name, labels, onRefusal, onBack }: ProposedContractViewModelInput): ProposedContractViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [contract, setContract] = useState<ProposedApiContract | null>(null);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setContract(null);
    api.proposedApiContract(name).then(read => {
      if (thisReading === reading.current) {
        setContract(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const facts = contract && contractFacts(label, contract);
  return {
    label,
    name,
    facts,
    operations: facts && contract ? operationBlocks(label, contract.operations) : null,
    empty: contract && !facts ? label('ui.proposedContract.none') : null,
    back: onBack
  };
}
