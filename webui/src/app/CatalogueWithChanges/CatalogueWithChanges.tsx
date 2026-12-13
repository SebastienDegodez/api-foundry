import { useState } from 'react';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChangesViewModelInput } from '../../changes/ui/useApiChangesViewModel/useApiChangesViewModel';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import type { CatalogueViewModelInput } from '../../catalogue/ui/useCatalogueViewModel/useCatalogueViewModel';
import { ProposedContractScreen } from '../../proposedContract/ui/ProposedContractScreen/ProposedContractScreen';
import type { ProposedContractViewModelInput } from '../../proposedContract/ui/useProposedContractViewModel/useProposedContractViewModel';

export type CatalogueWithChangesProps = Omit<CatalogueViewModelInput, 'onChanges' | 'onProposed' | 'api'> & {
  api: CatalogueViewModelInput['api'] & ApiChangesViewModelInput['api'] & ProposedContractViewModelInput['api'];
};

// The page of one API opened from the catalogue: its « Changements » (FR-301), or the proposed contract of an API without
// contract (EP-001-S15, FR-107).
type Opened = { page: 'changes' | 'proposed'; name: string };

// The catalogue of the portal, and the page of an API that replaces it while it is open.
export const CatalogueWithChanges = ({ api, labels, onRefusal }: CatalogueWithChangesProps) => {
  const [opened, setOpened] = useState<Opened | null>(null);
  const back = () => setOpened(null);
  if (opened === null) {
    return (
      <CatalogueScreen api={api} labels={labels} onRefusal={onRefusal}
        onChanges={name => setOpened({ page: 'changes', name })} onProposed={name => setOpened({ page: 'proposed', name })} />
    );
  }
  return opened.page === 'changes' ? (
    <ApiChangesScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />
  ) : (
    <ProposedContractScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />
  );
};
