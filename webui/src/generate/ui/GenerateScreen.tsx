import { GenerateView } from './GenerateView';
import { useGenerateViewModel, type GenerateViewModelInput } from './useGenerateViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const GenerateScreen = (input: GenerateViewModelInput) => (
  <GenerateView viewModel={useGenerateViewModel(input)} />
);
