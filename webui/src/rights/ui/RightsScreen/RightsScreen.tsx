import { RightsView } from '../RightsView/RightsView';
import { useRightsViewModel, type RightsViewModelInput } from '../useRightsViewModel/useRightsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const RightsScreen = (input: RightsViewModelInput) => <RightsView viewModel={useRightsViewModel(input)} />;
