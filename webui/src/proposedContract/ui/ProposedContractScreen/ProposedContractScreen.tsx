import { ProposedContractView } from '../ProposedContractView/ProposedContractView';
import { useProposedContractViewModel, type ProposedContractViewModelInput } from '../useProposedContractViewModel/useProposedContractViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ProposedContractScreen = (input: ProposedContractViewModelInput) => <ProposedContractView viewModel={useProposedContractViewModel(input)} />;
