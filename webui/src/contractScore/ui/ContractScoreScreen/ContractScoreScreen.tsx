import { ContractScoreView } from '../ContractScoreView/ContractScoreView';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from '../useContractScoreViewModel/useContractScoreViewModel';
import { useScoringViewModel } from '../useScoringViewModel/useScoringViewModel';

// Joins the ViewModels to the View; the only place that knows both.
export const ContractScoreScreen = (input: ContractScoreViewModelInput) => {
  const viewModel = useContractScoreViewModel(input);
  return <ContractScoreView viewModel={viewModel} scoring={useScoringViewModel({ ...input, onRestarted: viewModel.reread })} />;
};
