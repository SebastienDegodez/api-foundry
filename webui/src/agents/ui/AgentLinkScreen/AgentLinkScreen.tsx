import { AgentLinkView } from '../AgentLinkView/AgentLinkView';
import { useAgentLinkViewModel, type AgentLinkViewModelInput } from '../useAgentLinkViewModel/useAgentLinkViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const AgentLinkScreen = (input: AgentLinkViewModelInput) => <AgentLinkView viewModel={useAgentLinkViewModel(input)} />;
