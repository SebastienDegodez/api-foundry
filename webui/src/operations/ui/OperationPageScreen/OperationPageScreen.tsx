import { OperationPageView } from '../OperationPageView/OperationPageView';
import { useOperationPageViewModel, type OperationPageViewModelInput } from '../useOperationPageViewModel/useOperationPageViewModel';
import { useTryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';

// Joins the ViewModels to the View; the only place that knows them all. The trial on the mock reads the operation the page shows.
export const OperationPageScreen = (input: OperationPageViewModelInput) => {
  const viewModel = useOperationPageViewModel(input);
  const trial = useTryOnMockViewModel({
    api: input.api, name: input.name, operation: viewModel.operation?.name ?? null, trial: viewModel.operation?.trial ?? null, labels: input.labels
  });
  return <OperationPageView viewModel={viewModel} trial={trial} />;
};
