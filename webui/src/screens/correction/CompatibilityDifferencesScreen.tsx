import { CompatibilityDifferencesView } from './CompatibilityDifferencesView';
import {
  useCompatibilityDifferencesViewModel,
  type CompatibilityDifferencesViewModelInput
} from './useCompatibilityDifferencesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const CompatibilityDifferencesScreen = (input: CompatibilityDifferencesViewModelInput) => (
  <CompatibilityDifferencesView viewModel={useCompatibilityDifferencesViewModel(input)} />
);
