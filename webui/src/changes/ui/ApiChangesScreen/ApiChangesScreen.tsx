import { ApiChangesView } from '../ApiChangesView/ApiChangesView';
import { useApiChangesViewModel, type ApiChangesViewModelInput } from '../useApiChangesViewModel/useApiChangesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ApiChangesScreen = (input: ApiChangesViewModelInput) => <ApiChangesView viewModel={useApiChangesViewModel(input)} />;
