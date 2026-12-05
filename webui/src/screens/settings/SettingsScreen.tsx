import { SettingsView } from './SettingsView';
import { useSettingsViewModel, type SettingsViewModelInput } from './useSettingsViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const SettingsScreen = (input: SettingsViewModelInput) => <SettingsView viewModel={useSettingsViewModel(input)} />;
