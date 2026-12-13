import type { SearchEntry, SearchViewModel } from '../useSearchViewModel';

export type SearchResultsProps = Pick<SearchViewModel, 'label' | 'results' | 'none' | 'more' | 'chosen' | 'choose'>;

// What each result is: a screen, an API of Microcks, or what the catalogue found (an API, an operation, a field).
const what = (label: SearchViewModel['label'], result: SearchEntry) => {
  if (result.kind === 'catalogue') {
    return result.what;
  }
  return label(result.kind === 'screen' ? 'ui.search.screen' : 'ui.search.api');
};

// The results under the search field, the listbox of its combobox: each screen, name of the catalogue or API found, and
// what it is; « Aucun résultat pour « … » » when nothing is found, and « précisez la recherche » when the catalogue found
// more than it shows.
export const SearchResults = ({ label, results, none, more, chosen, choose }: SearchResultsProps) => (
  <ul id="search-results" className="results" role="listbox" aria-label={label('ui.search.label')}>
    {results.length > 0 ? results.map((result, index) => (
      <li key={result.key} id={`search-result-${index}`} role="option" aria-selected={index === chosen}
        onMouseDown={event => event.preventDefault()} onClick={() => choose(result)}>
        <span>{result.text}</span>
        {' '}<span className="kind">{what(label, result)}</span>
      </li>
    )) : <li className="none" role="option" aria-selected="false" aria-disabled="true">{none}</li>}
    {more ? <li className="more" role="option" aria-selected="false" aria-disabled="true">{more}</li> : null}
  </ul>
);
