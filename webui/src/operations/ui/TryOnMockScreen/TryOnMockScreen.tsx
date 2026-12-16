import { TryOnMockPanel } from '../TryOnMockPanel/TryOnMockPanel';
import { useTryOnMockViewModel, type TryOnMockViewModelInput } from '../useTryOnMockViewModel/useTryOnMockViewModel';

// Joins the ViewModel of the trial to its View; the only place that knows both.
export type TryOnMockScreenProps = TryOnMockViewModelInput;

export const TryOnMockScreen = (input: TryOnMockScreenProps) => <TryOnMockPanel viewModel={useTryOnMockViewModel(input)} />;
