import { PartnerMocks } from '../PartnerMocks/PartnerMocks';
import { PartnerOpeningsView } from '../PartnerOpeningsView/PartnerOpeningsView';
import { usePartnerMocksViewModel } from '../usePartnerMocksViewModel/usePartnerMocksViewModel';
import { usePartnerOpeningsViewModel, type PartnerOpeningsViewModelInput } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';

// Joins the ViewModels to their Views; the only place that knows both.
export const PartnerOpeningsScreen = (input: PartnerOpeningsViewModelInput) => {
  const openings = usePartnerOpeningsViewModel(input);
  const mocks = usePartnerMocksViewModel({ api: input.api, name: input.name, labels: input.labels, decided: openings.journal[0]?.key ?? '' });
  return <PartnerOpeningsView viewModel={openings}><PartnerMocks viewModel={mocks} /></PartnerOpeningsView>;
};
