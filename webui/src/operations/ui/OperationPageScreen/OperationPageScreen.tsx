import type { ReactNode } from 'react';
import { OperationPageView } from '../OperationPageView/OperationPageView';
import { TryOnMockScreen } from '../TryOnMockScreen/TryOnMockScreen';
import { useOperationPageViewModel, type OperationPageViewModelInput } from '../useOperationPageViewModel/useOperationPageViewModel';

// Joins the ViewModels to the Views; the only place that knows both. The panel « Essayer » is built for the operation
// chosen once its trial is open, keyed by the operation, so that another operation starts it again. The content of the tab
// « Changements » comes from app/, which joins the changes of the API to its page (EP-001-S24).
export type OperationPageScreenProps = Omit<OperationPageViewModelInput, 'changes'> & { changesPanel?: ReactNode };

export const OperationPageScreen = ({ changesPanel = null, ...input }: OperationPageScreenProps) => {
  const viewModel = useOperationPageViewModel({ ...input, changes: changesPanel !== null });
  const trialPanel = viewModel.trial && viewModel.operation ? (
    <TryOnMockScreen key={viewModel.operation.name} api={input.api} name={input.name} operation={viewModel.operation.name}
      trial={viewModel.trial} labels={input.labels} onClose={viewModel.closeTrial} />
  ) : null;
  return <OperationPageView viewModel={viewModel} trialPanel={trialPanel} changesPanel={changesPanel} />;
};
