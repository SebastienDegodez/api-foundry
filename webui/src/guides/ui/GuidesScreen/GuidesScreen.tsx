import { GuidesView } from '../GuidesView/GuidesView';
import { useGuidesViewModel, type GuidesViewModelInput } from '../useGuidesViewModel/useGuidesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const GuidesScreen = (input: GuidesViewModelInput) => <GuidesView viewModel={useGuidesViewModel(input)} />;
