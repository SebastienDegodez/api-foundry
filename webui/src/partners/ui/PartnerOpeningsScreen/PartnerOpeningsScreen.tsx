import { PartnerOpeningsView } from '../PartnerOpeningsView/PartnerOpeningsView';
import { usePartnerOpeningsViewModel, type PartnerOpeningsViewModelInput } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerOpeningsScreen = (input: PartnerOpeningsViewModelInput) => <PartnerOpeningsView viewModel={usePartnerOpeningsViewModel(input)} />;
