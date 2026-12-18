import { RecentChangesPageView } from '../RecentChangesPageView/RecentChangesPageView';
import { useRecentChangesViewModel, type RecentChangesViewModelInput } from '../useRecentChangesViewModel/useRecentChangesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const RecentChangesPageScreen = (input: RecentChangesViewModelInput) => <RecentChangesPageView viewModel={useRecentChangesViewModel(input)} />;
