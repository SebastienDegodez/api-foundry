import { ContractScoreView } from '../ContractScoreView/ContractScoreView';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from '../useContractScoreViewModel/useContractScoreViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ContractScoreScreen = (input: ContractScoreViewModelInput) => <ContractScoreView viewModel={useContractScoreViewModel(input)} />;
