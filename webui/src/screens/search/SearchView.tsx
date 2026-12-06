import type { SearchViewModel } from './useSearchViewModel';

// Zone 1 of Foundry standalone (PRD §19): the search field of the top bar and its results, a combobox.
export const SearchView = ({ viewModel: vm }: { viewModel: SearchViewModel }) => (
  <div className="search" role="search">
    <label className="hidden" htmlFor="search">{vm.label('ui.search.label')}</label>
    {' '}<input id="search" ref={vm.field} value={vm.query} type="search" autoComplete="off" placeholder={vm.label('ui.search.placeholder')}
      role="combobox" aria-autocomplete="list" aria-expanded={vm.open} aria-controls="search-results"
      aria-activedescendant={vm.chosen >= 0 ? `search-result-${vm.chosen}` : undefined}
      onFocus={vm.focus} onBlur={vm.blur} onChange={event => vm.type(event.target.value)} onKeyDown={vm.key} />
    {vm.query.trim() === '' ? <kbd aria-hidden="true">{vm.keys}</kbd> : null}
    {vm.open ? (
      <ul id="search-results" className="results" role="listbox" aria-label={vm.label('ui.search.label')}>
        {vm.results.length > 0 ? vm.results.map((result, index) => (
          <li key={result.key} id={`search-result-${index}`} role="option" aria-selected={index === vm.chosen}
            onMouseDown={event => event.preventDefault()} onClick={() => vm.choose(result)}>
            <span>{result.text}</span>
            {' '}<span className="kind">{vm.label(result.kind === 'screen' ? 'ui.search.screen' : 'ui.search.api')}</span>
          </li>
        )) : <li className="none" role="option" aria-selected="false" aria-disabled="true">{vm.label('ui.search.none')}</li>}
      </ul>
    ) : null}
  </div>
);
