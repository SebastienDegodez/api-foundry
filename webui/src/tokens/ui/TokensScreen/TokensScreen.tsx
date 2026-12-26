import { TokensView } from '../TokensView/TokensView';
import { useTokensViewModel, type TokensViewModelInput } from '../useTokensViewModel/useTokensViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const TokensScreen = (input: TokensViewModelInput) => <TokensView viewModel={useTokensViewModel(input)} />;
