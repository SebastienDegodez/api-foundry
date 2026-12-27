import { ContributionView } from '../ContributionView/ContributionView';
import { useContributionViewModel, type ContributionViewModelInput } from '../useContributionViewModel/useContributionViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ContributionScreen = (input: ContributionViewModelInput) => <ContributionView viewModel={useContributionViewModel(input)} />;
