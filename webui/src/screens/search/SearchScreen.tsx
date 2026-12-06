import { SearchView } from './SearchView';
import { useSearchViewModel, type SearchViewModelInput } from './useSearchViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const SearchScreen = (input: SearchViewModelInput) => <SearchView viewModel={useSearchViewModel(input)} />;
