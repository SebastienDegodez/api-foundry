import type { SearchViewModel } from '../useSearchViewModel';

export type SearchResultsProps = Pick<SearchViewModel, 'label' | 'results' | 'chosen' | 'choose'>;

// The results under the search field, the listbox of its combobox: each screen or API found, and what it is.
export const SearchResults = ({ label, results, chosen, choose }: SearchResultsProps) => (
  <ul id="search-results" className="results" role="listbox" aria-label={label('ui.search.label')}>
    {results.length > 0 ? results.map((result, index) => (
      <li key={result.key} id={`search-result-${index}`} role="option" aria-selected={index === chosen}
        onMouseDown={event => event.preventDefault()} onClick={() => choose(result)}>
        <span>{result.text}</span>
        {' '}<span className="kind">{label(result.kind === 'screen' ? 'ui.search.screen' : 'ui.search.api')}</span>
      </li>
    )) : <li className="none" role="option" aria-selected="false" aria-disabled="true">{label('ui.search.none')}</li>}
  </ul>
);
