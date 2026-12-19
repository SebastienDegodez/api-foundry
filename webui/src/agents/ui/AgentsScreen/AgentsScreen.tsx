import { AgentsView } from '../AgentsView/AgentsView';
import { useAgentsViewModel, type AgentsViewModelInput } from '../useAgentsViewModel/useAgentsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const AgentsScreen = (input: AgentsViewModelInput) => <AgentsView viewModel={useAgentsViewModel(input)} />;
