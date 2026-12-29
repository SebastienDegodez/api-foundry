import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import type { SearchGateway } from '../application/SearchGateway';
import { foundKind, foundText, moreText } from '../application/catalogueSearch';
import type { CatalogueSearch, CatalogueSearchResult, ImportedApi } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { moved, searchResults, type SearchResult } from '../../shared/application/navigation';

export type SearchViewModelInput = {
  api: SearchGateway;
  labels: Labels;
  // The page that holds the element: ⌘K or Ctrl+K reaches the search from anywhere on it.
  page: Document;
  // A screen that cannot open yet (the Review without a proposal) is not offered.
  disabled?: Record<string, boolean>;
  // On a page of the portal (EP-001-S17), « / » typed outside a field reaches the search too, and the field shows it.
  slash?: boolean;
  onScreen: (screen: string) => void;
  onApi: (api: ImportedApi) => void;
  // An API, an operation or a field of the catalogue chosen: its page opens (EP-001-S05).
  onFound: (found: CatalogueSearchResult) => void;
};

// A result of the search: a screen, an API of Microcks, or a name of the catalogue, with what it is.
export type SearchEntry = SearchResult<ImportedApi> | { kind: 'catalogue'; key: string; text: string; found: CatalogueSearchResult; what: string };

export type SearchViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  query: string;
  results: SearchEntry[];
  // « Aucun résultat pour « xyzzy » », shown when nothing is found.
  none: string;
  // « 50 résultats sur 60 : précisez la recherche » when the catalogue found more than it shows.
  more: string | null;
  open: boolean;
  chosen: number;
  keys: string;
  field: React.RefObject<HTMLInputElement | null>;
  type: (query: string) => void;
  focus: () => void;
  blur: () => void;
  key: (event: KeyboardEvent<HTMLInputElement>) => void;
  choose: (result: SearchEntry) => void;
};

const NOTHING_FOUND: CatalogueSearch = { results: [], total: 0 };

const NONE_DISABLED: Record<string, boolean> = {};

// Where a typed « / » is text: a field, a text area, a list or an editable text, inside the shadow root of the element too.
const typedInAField = (event: globalThis.KeyboardEvent) => {
  const target = event.composedPath()[0];
  return target instanceof Element && target.closest('input, textarea, select, [contenteditable]:not([contenteditable="false"])') !== null;
};

// « / » alone, typed outside a field.
const slashOutsideAField = (event: globalThis.KeyboardEvent) =>
  event.key === '/' && !event.ctrlKey && !event.metaKey && !event.altKey && !typedInAField(event);

// The shortcut the field shows, read once: ⌘K on a Mac, Ctrl K elsewhere.
const shortcutKeys = () => {
  const platform = (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ?? navigator.userAgent ?? '';
  return /mac|iphone|ipad/i.test(platform) ? '⌘K' : 'Ctrl K';
};

// Zone 1 of Foundry standalone (PRD §19): the search of the top bar. It finds a screen, an API, an operation or a field of
// the catalogue (EP-001-S05, FR-106) or an API of Microcks by its name and opens it. It decides nothing: the APIs of
// Microcks are those GET /api/microcks/apis answers, read once it is first used; the catalogue finds, ranks and counts its
// names for each text typed, and an answer that comes after the text changed is dropped.
export const useSearchViewModel = ({ api, labels, page, disabled = NONE_DISABLED, slash = false, onScreen, onApi, onFound }: SearchViewModelInput): SearchViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [query, setQuery] = useState('');
  const [apis, setApis] = useState<ImportedApi[]>([]);
  const [chosen, setChosen] = useState(-1);
  const [focused, setFocused] = useState(false);
  const asked = useRef(false);
  const field = useRef<HTMLInputElement | null>(null);
  const typed = query.trim();
  const [answer, setAnswer] = useState<{ text: string; found: CatalogueSearch } | null>(null);
  const catalogue = answer?.text === typed ? answer.found : NOTHING_FOUND;
  const results = useMemo(() => {
    const local = searchResults(label, query, apis, disabled);
    const found: SearchEntry[] = catalogue.results.map(result => ({
      kind: 'catalogue', key: `catalogue ${result.kind} ${result.api} ${result.operation ?? ''} ${result.field ?? result.skill ?? ''}`,
      text: foundText(label, result), found: result, what: foundKind(label, result)
    }));
    return [...local.filter(result => result.kind === 'screen'), ...found, ...local.filter(result => result.kind !== 'screen')];
  }, [label, query, apis, disabled, catalogue]);
  const [keys] = useState(shortcutKeys);

  const ask = () => {
    if (asked.current) {
      return;
    }
    asked.current = true;
    api.microcksApis().then(setApis, () => {
      setApis([]);
      asked.current = false;
    });
  };

  const choose = (result: SearchEntry) => {
    setQuery('');
    setChosen(-1);
    if (result.kind === 'screen') {
      onScreen(result.screen);
    } else if (result.kind === 'catalogue') {
      onFound(result.found);
    } else {
      onApi(result.api);
    }
  };

  useEffect(() => {
    if (typed === '') {
      return;
    }
    let current = true;
    api.searchCatalogue(typed).then(
      found => current && setAnswer({ text: typed, found }),
      () => current && setAnswer({ text: typed, found: NOTHING_FOUND })
    );
    return () => {
      current = false;
    };
  }, [api, typed]);

  useEffect(() => {
    const shortcut = (event: globalThis.KeyboardEvent) => {
      if (((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') || (slash && slashOutsideAField(event))) {
        event.preventDefault();
        field.current?.focus();
      }
    };
    page.addEventListener('keydown', shortcut);
    return () => page.removeEventListener('keydown', shortcut);
  }, [page, slash]);

  return {
    label, query, results, chosen, keys: slash ? '/' : keys, field,
    none: label('ui.search.noneFor', typed),
    more: moreText(label, catalogue.results.length, catalogue.total),
    open: focused && typed !== '',
    type: typed => {
      ask();
      setChosen(-1);
      setQuery(typed);
    },
    focus: () => {
      setFocused(true);
      ask();
    },
    blur: () => setFocused(false),
    key: event => {
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
        event.preventDefault();
        setChosen(moved(chosen, event.key === 'ArrowDown' ? 1 : -1, results.length));
      } else if (event.key === 'Enter' && results.length > 0) {
        event.preventDefault();
        choose(results[Math.max(chosen, 0)]!);
      } else if (event.key === 'Escape') {
        setQuery('');
        setChosen(-1);
      }
    },
    choose
  };
};
