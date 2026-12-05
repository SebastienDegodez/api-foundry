import { NavigationView } from './NavigationView';
import { useNavigationViewModel, type NavigationViewModelInput } from './useNavigationViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const NavigationScreen = (input: NavigationViewModelInput) => (
  <NavigationView viewModel={useNavigationViewModel(input)} />
);
