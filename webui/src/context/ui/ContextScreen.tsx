import { ContextView } from './ContextView';
import { useContextViewModel, type ContextViewModelInput } from './useContextViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ContextScreen = (input: ContextViewModelInput) => <ContextView viewModel={useContextViewModel(input)} />;
