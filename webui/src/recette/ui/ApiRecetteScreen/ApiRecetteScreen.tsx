import { ApiRecetteView } from '../ApiRecetteView/ApiRecetteView';
import { useApiRecetteViewModel, type ApiRecetteViewModelInput } from '../useApiRecetteViewModel/useApiRecetteViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ApiRecetteScreen = (input: ApiRecetteViewModelInput) => <ApiRecetteView viewModel={useApiRecetteViewModel(input)} />;
