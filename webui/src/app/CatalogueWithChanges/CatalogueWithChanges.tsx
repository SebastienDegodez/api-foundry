import { useState } from 'react';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChangesViewModelInput } from '../../changes/ui/useApiChangesViewModel/useApiChangesViewModel';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import type { CatalogueViewModelInput } from '../../catalogue/ui/useCatalogueViewModel/useCatalogueViewModel';
import { OperationPageScreen } from '../../operations/ui/OperationPageScreen/OperationPageScreen';
import type { OperationPageViewModelInput } from '../../operations/ui/useOperationPageViewModel/useOperationPageViewModel';
import { ProposedContractScreen } from '../../proposedContract/ui/ProposedContractScreen/ProposedContractScreen';
import type { ProposedContractViewModelInput } from '../../proposedContract/ui/useProposedContractViewModel/useProposedContractViewModel';

export type CatalogueWithChangesProps = Omit<CatalogueViewModelInput, 'onChanges' | 'onOperations' | 'onProposed' | 'api'> & {
  api: CatalogueViewModelInput['api'] & ApiChangesViewModelInput['api'] & OperationPageViewModelInput['api'] & ProposedContractViewModelInput['api'];
};

// The page of one API opened from the catalogue: its « Changements » (FR-301), its operations (FR-103), or the proposed
// contract of an API without contract (EP-001-S15, FR-107).
type Opened = { page: 'changes' | 'operations' | 'proposed'; name: string };

// The catalogue of the portal, and the page of an API that replaces it while it is open, a new screen for each API.
export const CatalogueWithChanges = ({ api, labels, onRefusal }: CatalogueWithChangesProps) => {
  const [opened, setOpened] = useState<Opened | null>(null);
  const back = () => setOpened(null);
  if (opened === null) {
    return (
      <CatalogueScreen api={api} labels={labels} onRefusal={onRefusal}
        onChanges={name => setOpened({ page: 'changes', name })} onOperations={name => setOpened({ page: 'operations', name })}
        onProposed={name => setOpened({ page: 'proposed', name })} />
    );
  }
  switch (opened.page) {
    case 'changes':
      return <ApiChangesScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />;
    case 'operations':
      return <OperationPageScreen key={opened.name} api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />;
    case 'proposed':
      return <ProposedContractScreen api={api} name={opened.name} labels={labels} onRefusal={onRefusal} onBack={back} />;
  }
};
