import { ConnectAgentView } from '../ConnectAgentView/ConnectAgentView';
import { useConnectAgentViewModel, type ConnectAgentViewModelInput } from '../useConnectAgentViewModel/useConnectAgentViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ConnectAgentScreen = (input: ConnectAgentViewModelInput) => <ConnectAgentView viewModel={useConnectAgentViewModel(input)} />;
