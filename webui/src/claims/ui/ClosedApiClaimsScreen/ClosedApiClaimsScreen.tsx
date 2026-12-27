import { ClosedApiClaimsView } from '../ClosedApiClaimsView/ClosedApiClaimsView';
import { useClosedApiClaimsViewModel, type ClosedApiClaimsViewModelInput } from '../useClosedApiClaimsViewModel/useClosedApiClaimsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ClosedApiClaimsScreen = (input: ClosedApiClaimsViewModelInput) => <ClosedApiClaimsView viewModel={useClosedApiClaimsViewModel(input)} />;
