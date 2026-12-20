import { ApiVisibilityView } from '../ApiVisibilityView/ApiVisibilityView';
import { useApiVisibilityViewModel, type ApiVisibilityViewModelInput } from '../useApiVisibilityViewModel/useApiVisibilityViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ApiVisibilityScreen = (input: ApiVisibilityViewModelInput) => <ApiVisibilityView viewModel={useApiVisibilityViewModel(input)} />;
