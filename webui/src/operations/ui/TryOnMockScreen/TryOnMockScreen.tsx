import { TryOnMockPanel } from '../TryOnMockPanel/TryOnMockPanel';
import { useTryOnMockViewModel, type TryOnMockViewModelInput } from '../useTryOnMockViewModel/useTryOnMockViewModel';

// The panel « Essayer » joined to its ViewModel (EP-001-S08).
export const TryOnMockScreen = (input: TryOnMockViewModelInput) => <TryOnMockPanel viewModel={useTryOnMockViewModel(input)} />;
