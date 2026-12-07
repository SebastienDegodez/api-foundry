import { OnboardingView } from './OnboardingView';
import { useOnboardingViewModel, type OnboardingViewModelInput } from './useOnboardingViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const OnboardingScreen = (input: OnboardingViewModelInput) => <OnboardingView viewModel={useOnboardingViewModel(input)} />;
