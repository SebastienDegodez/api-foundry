import { SearchResults } from './SearchResults/SearchResults';
import type { SearchViewModel } from './useSearchViewModel';

export type SearchViewProps = { viewModel: SearchViewModel };

// Zone 1 of Foundry standalone (PRD §19): the search field of the top bar and its results, a combobox.
export const SearchView = ({ viewModel: vm }: SearchViewProps) => (
  <div className="search" role="search">
    <label className="hidden" htmlFor="search">{vm.label('ui.search.label')}</label>
    {' '}<input id="search" ref={vm.field} value={vm.query} type="search" autoComplete="off" placeholder={vm.label('ui.search.placeholder')}
      role="combobox" aria-autocomplete="list" aria-expanded={vm.open} aria-controls="search-results"
      aria-activedescendant={vm.chosen >= 0 ? `search-result-${vm.chosen}` : undefined}
      onFocus={vm.focus} onBlur={vm.blur} onChange={event => vm.type(event.target.value)} onKeyDown={vm.key} />
    {vm.query.trim() === '' ? <kbd aria-hidden="true">{vm.keys}</kbd> : null}
    {vm.open ? <SearchResults label={vm.label} results={vm.results} none={vm.none} more={vm.more} chosen={vm.chosen} choose={vm.choose} /> : null}
  </div>
);
