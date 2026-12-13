import { OperationPageView } from '../OperationPageView/OperationPageView';
import { useOperationPageViewModel, type OperationPageViewModelInput } from '../useOperationPageViewModel/useOperationPageViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const OperationPageScreen = (input: OperationPageViewModelInput) => <OperationPageView viewModel={useOperationPageViewModel(input)} />;
