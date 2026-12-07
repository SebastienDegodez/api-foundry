import { OverviewView } from './OverviewView';
import { useOverviewViewModel, type OverviewViewModelInput } from './useOverviewViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const OverviewScreen = (input: OverviewViewModelInput) => (
  <OverviewView viewModel={useOverviewViewModel(input)} />
);
