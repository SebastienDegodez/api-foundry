import { ContractCoverageView } from './ContractCoverageView';
import { useContractCoverageViewModel, type ContractCoverageViewModelInput } from './useContractCoverageViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ContractCoverageScreen = (input: ContractCoverageViewModelInput) => (
  <ContractCoverageView viewModel={useContractCoverageViewModel(input)} />
);
