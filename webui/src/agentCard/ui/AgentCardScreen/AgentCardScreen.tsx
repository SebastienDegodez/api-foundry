import { AgentCardView } from '../AgentCardView/AgentCardView';
import { useAgentCardViewModel, type AgentCardViewModelInput } from '../useAgentCardViewModel/useAgentCardViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const AgentCardScreen = (input: AgentCardViewModelInput) => <AgentCardView viewModel={useAgentCardViewModel(input)} />;
