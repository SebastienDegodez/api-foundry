import { PartnerChangesView } from '../PartnerChangesView/PartnerChangesView';
import { usePartnerChangesViewModel, type PartnerChangesViewModelInput } from '../usePartnerChangesViewModel/usePartnerChangesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerChangesScreen = (input: PartnerChangesViewModelInput) => <PartnerChangesView viewModel={usePartnerChangesViewModel(input)} />;
