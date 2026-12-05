import { FollowUpView } from './FollowUpView';
import { useFollowUpViewModel, type FollowUpViewModelInput } from './useFollowUpViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const FollowUpScreen = (input: FollowUpViewModelInput) => <FollowUpView viewModel={useFollowUpViewModel(input)} />;
