import { ContractCoverageScreen } from './ContractCoverageScreen';
import { TrafficCoverageView } from './TrafficCoverageView';
import { useTrafficCoverageViewModel, type TrafficCoverageViewModelInput } from './useTrafficCoverageViewModel';

export type TrafficCoverageScreenProps = TrafficCoverageViewModelInput;

// Joins the ViewModels to the Views; the only place that knows them all.
export const TrafficCoverageScreen = (input: TrafficCoverageScreenProps) => {
  const viewModel = useTrafficCoverageViewModel(input);
  return <TrafficCoverageView viewModel={viewModel} coverage={<ContractCoverageScreen labels={input.labels} coverage={viewModel.coverage.data} />} />;
};
