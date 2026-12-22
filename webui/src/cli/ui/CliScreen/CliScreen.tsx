import { CliView } from '../CliView/CliView';
import { useCliViewModel, type CliViewModelInput } from '../useCliViewModel/useCliViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const CliScreen = (input: CliViewModelInput) => <CliView viewModel={useCliViewModel(input)} />;
