import { PartnerToolsView } from '../PartnerToolsView/PartnerToolsView';
import { usePartnerToolsViewModel, type PartnerToolsViewModelInput } from '../usePartnerToolsViewModel/usePartnerToolsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerToolsScreen = (input: PartnerToolsViewModelInput) => <PartnerToolsView viewModel={usePartnerToolsViewModel(input)} />;
