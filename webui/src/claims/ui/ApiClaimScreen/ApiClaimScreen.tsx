import { ApiClaimView } from '../ApiClaimView/ApiClaimView';
import { useApiClaimViewModel, type ApiClaimViewModelInput } from '../useApiClaimViewModel/useApiClaimViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ApiClaimScreen = (input: ApiClaimViewModelInput) => <ApiClaimView viewModel={useApiClaimViewModel(input)} />;
