// The ViewModel of the « Changements » page of an API (FR-301, NFR-03), standalone only: each version a pull request
// proposes before its merge, compared with the version in force (« v2.4.1 → v3.0.0 »), proposed or « fusionnée le »,
// « comparée le », and its changes under their operation with the verdict of diff.classifier v1 as Foundry kept it; or
// « première version, rien à comparer », dated by its import; the replay pull request of each version (FR-302) and the date
// of the last verification, « ancienne » beyond the threshold; under each breaking change its migration guide published or
// « guide de migration non publié » (FR-304), and the address of the page in Markdown for an agent (FR-201). Read only: the page reads what the last pass of the
// projection kept, never Microcks nor the forge, and classifies nothing. A refusal is shown by the shell; an answer is
// dropped when it is no longer the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiChanges } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { ApiChangesGateway } from '../../application/ApiChangesGateway';
import { changesContextUrl, comparisonBlocks, verificationText, withoutComparison, type ComparisonBlock, type VerificationBlock } from '../../application/changes';

export type ApiChangesViewModelInput = {
  api: ApiChangesGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the catalogue.
  onBack: () => void;
};

export type ApiChangesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  name: string;
  // Once the page is read, the most recent first.
  comparisons: ComparisonBlock[] | null;
  // When the page is read and lists no comparison: « première version, rien à comparer · importée le … », or none being
  // compared.
  empty: string | null;
  // « vérifiée le … » and « ancienne » beyond the threshold (NFR-03); none before the page is read or the first pass.
  verification: VerificationBlock | null;
  // The address of this page in Markdown for an agent (FR-201).
  contextUrl: string;
  back: () => void;
};

export function useApiChangesViewModel({ api, name, labels, onRefusal, onBack }: ApiChangesViewModelInput): ApiChangesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [changes, setChanges] = useState<ApiChanges | null>(null);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setChanges(null);
    api.apiChanges(name).then(read => {
      if (thisReading === reading.current) {
        setChanges(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  return {
    label,
    name,
    comparisons: changes && comparisonBlocks(labels, changes.comparisons),
    empty: changes && withoutComparison(labels, changes),
    verification: changes && verificationText(labels, changes),
    contextUrl: changesContextUrl(api, name),
    back: onBack
  };
}
