import { PartnerOperationView } from '../PartnerOperationView/PartnerOperationView';
import { usePartnerOperationViewModel, type PartnerOperationViewModelInput } from '../usePartnerOperationViewModel/usePartnerOperationViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerOperationScreen = (input: PartnerOperationViewModelInput) => <PartnerOperationView viewModel={usePartnerOperationViewModel(input)} />;
