import { MigrationGuidesView } from '../MigrationGuidesView/MigrationGuidesView';
import { useMigrationGuidesViewModel, type MigrationGuidesViewModelInput } from '../useMigrationGuidesViewModel/useMigrationGuidesViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const MigrationGuidesScreen = (input: MigrationGuidesViewModelInput) => <MigrationGuidesView viewModel={useMigrationGuidesViewModel(input)} />;
