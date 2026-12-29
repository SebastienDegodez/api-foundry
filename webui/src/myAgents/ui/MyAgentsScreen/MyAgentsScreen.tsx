import { MyAgentsView } from '../MyAgentsView/MyAgentsView';
import { useMyAgentsViewModel, type MyAgentsViewModelInput } from '../useMyAgentsViewModel/useMyAgentsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const MyAgentsScreen = (input: MyAgentsViewModelInput) => <MyAgentsView viewModel={useMyAgentsViewModel(input)} />;
