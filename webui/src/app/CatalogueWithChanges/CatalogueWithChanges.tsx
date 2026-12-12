import { useState } from 'react';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChangesViewModelInput } from '../../changes/ui/useApiChangesViewModel/useApiChangesViewModel';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import type { CatalogueViewModelInput } from '../../catalogue/ui/useCatalogueViewModel/useCatalogueViewModel';
import { OperationPageScreen } from '../../operations/ui/OperationPageScreen/OperationPageScreen';
import type { OperationPageViewModelInput } from '../../operations/ui/useOperationPageViewModel/useOperationPageViewModel';

export type CatalogueWithChangesProps = Omit<CatalogueViewModelInput, 'onChanges' | 'onOperations' | 'api'> & {
  api: CatalogueViewModelInput['api'] & ApiChangesViewModelInput['api'] & OperationPageViewModelInput['api'];
};

// The page of an API opened from the catalogue: its « Changements » (FR-301) or its operations (FR-103).
type Opened = { api: string; page: 'changes' | 'operations' };

// The catalogue of the portal, and the page of an API that replaces it while it is open: its « Changements » page
// (FR-301) or the page of its operations (FR-103), a new screen for each API.
export const CatalogueWithChanges = ({ api, labels, onRefusal }: CatalogueWithChangesProps) => {
  const [opened, setOpened] = useState<Opened | null>(null);
  const back = () => setOpened(null);
  if (opened === null) {
    return (
      <CatalogueScreen api={api} labels={labels} onRefusal={onRefusal}
        onChanges={name => setOpened({ api: name, page: 'changes' })} onOperations={name => setOpened({ api: name, page: 'operations' })} />
    );
  }
  return opened.page === 'changes'
    ? <ApiChangesScreen api={api} name={opened.api} labels={labels} onRefusal={onRefusal} onBack={back} />
    : <OperationPageScreen key={opened.api} api={api} name={opened.api} labels={labels} onRefusal={onRefusal} onBack={back} />;
};
