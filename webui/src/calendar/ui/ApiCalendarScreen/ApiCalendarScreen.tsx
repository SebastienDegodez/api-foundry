import { ApiCalendarView } from '../ApiCalendarView/ApiCalendarView';
import { useApiCalendarViewModel, type ApiCalendarViewModelInput } from '../useApiCalendarViewModel/useApiCalendarViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ApiCalendarScreen = (input: ApiCalendarViewModelInput) => <ApiCalendarView viewModel={useApiCalendarViewModel(input)} />;
