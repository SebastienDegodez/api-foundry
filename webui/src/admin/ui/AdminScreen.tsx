import { AdminView } from './AdminView';
import { useAdminViewModel, type AdminViewModelInput } from './useAdminViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const AdminScreen = (input: AdminViewModelInput) => <AdminView viewModel={useAdminViewModel(input)} />;
