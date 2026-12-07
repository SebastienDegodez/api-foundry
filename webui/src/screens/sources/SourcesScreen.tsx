import { PathPatternsView } from './PathPatternsView';
import { SourceContractsView } from './SourceContractsView';
import { SourcesView } from './SourcesView';
import { usePathPatternsViewModel } from './usePathPatternsViewModel';
import { useSourceContractsViewModel } from './useSourceContractsViewModel';
import { useSourcesViewModel, type SourcesViewModelInput } from './useSourcesViewModel';

// Joins the ViewModels to the Views; the only place that knows both. The contracts and the path patterns of the screen
// are zones of their own, with their own ViewModel.
export const SourcesScreen = (input: SourcesViewModelInput) => {
  const { api, labels, onRefusal } = input;
  const sources = useSourcesViewModel(input);
  const contracts = useSourceContractsViewModel({ api, labels, onRefusal });
  const patterns = usePathPatternsViewModel({ api, labels, onRefusal });
  return (
    <SourcesView
      viewModel={sources}
      contracts={<SourceContractsView viewModel={contracts} />}
      patterns={<PathPatternsView viewModel={patterns} />}
    />
  );
};
