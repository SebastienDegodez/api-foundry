import { PartnerApiView } from '../PartnerApiView/PartnerApiView';
import { usePartnerApiViewModel, type PartnerApiViewModelInput } from '../usePartnerApiViewModel/usePartnerApiViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PartnerApiScreen = (input: PartnerApiViewModelInput) => <PartnerApiView viewModel={usePartnerApiViewModel(input)} />;
