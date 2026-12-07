import { WorkflowsView } from './WorkflowsView';
import { useWorkflowsViewModel, type WorkflowsViewModelInput } from './useWorkflowsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const WorkflowsScreen = (input: WorkflowsViewModelInput) => <WorkflowsView viewModel={useWorkflowsViewModel(input)} />;
