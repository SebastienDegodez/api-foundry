import { ContractScoreView } from '../ContractScoreView/ContractScoreView';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from '../useContractScoreViewModel/useContractScoreViewModel';
import { useScoringViewModel } from '../useScoringViewModel/useScoringViewModel';

// Joins the ViewModels to the View; the only place that knows both.
export const ContractScoreScreen = (input: ContractScoreViewModelInput) =>
  <ContractScoreView viewModel={useContractScoreViewModel(input)} scoring={useScoringViewModel(input)} />;
