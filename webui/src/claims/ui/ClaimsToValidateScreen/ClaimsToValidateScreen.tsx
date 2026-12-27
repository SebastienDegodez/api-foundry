import { ClaimsToValidateView } from '../ClaimsToValidateView/ClaimsToValidateView';
import { useClaimsToValidateViewModel, type ClaimsToValidateViewModelInput } from '../useClaimsToValidateViewModel/useClaimsToValidateViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ClaimsToValidateScreen = (input: ClaimsToValidateViewModelInput) => <ClaimsToValidateView viewModel={useClaimsToValidateViewModel(input)} />;
