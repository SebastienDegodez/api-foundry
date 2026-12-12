import { useState } from 'react';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChangesViewModelInput } from '../../changes/ui/useApiChangesViewModel/useApiChangesViewModel';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import type { CatalogueViewModelInput } from '../../catalogue/ui/useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueWithChangesProps = Omit<CatalogueViewModelInput, 'onChanges' | 'api'> & {
  api: CatalogueViewModelInput['api'] & ApiChangesViewModelInput['api'];
};

// The catalogue of the portal, and the « Changements » page of an API that replaces it while it is open (FR-301).
export const CatalogueWithChanges = ({ api, labels, onRefusal }: CatalogueWithChangesProps) => {
  const [opened, setOpened] = useState<string | null>(null);
  return opened === null ? (
    <CatalogueScreen api={api} labels={labels} onRefusal={onRefusal} onChanges={setOpened} />
  ) : (
    <ApiChangesScreen api={api} name={opened} labels={labels} onRefusal={onRefusal} onBack={() => setOpened(null)} />
  );
};
