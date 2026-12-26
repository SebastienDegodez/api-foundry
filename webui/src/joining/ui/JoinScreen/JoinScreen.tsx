import { JoinView } from '../JoinView/JoinView';
import { useJoinViewModel, type JoinViewModelInput } from '../useJoinViewModel/useJoinViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const JoinScreen = (input: JoinViewModelInput) => <JoinView viewModel={useJoinViewModel(input)} />;
