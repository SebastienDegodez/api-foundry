import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import type { ImportedApi } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/application/labels';
import { moved, searchResults, type SearchResult } from '../../shared/application/navigation';

export type SearchViewModelInput = {
  api: FoundryApi;
  labels: Labels;
  // The page that holds the element: ⌘K or Ctrl+K reaches the search from anywhere on it.
  page: Document;
  // A screen that cannot open yet (the Review without a proposal) is not offered.
  disabled?: Record<string, boolean>;
  onScreen: (screen: string) => void;
  onApi: (api: ImportedApi) => void;
};

export type SearchViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  query: string;
  results: SearchResult<ImportedApi>[];
  open: boolean;
  chosen: number;
  keys: string;
  field: React.RefObject<HTMLInputElement | null>;
  type: (query: string) => void;
  focus: () => void;
  blur: () => void;
  key: (event: KeyboardEvent<HTMLInputElement>) => void;
  choose: (result: SearchResult<ImportedApi>) => void;
};

const NONE_DISABLED: Record<string, boolean> = {};

// The shortcut the field shows, read once: ⌘K on a Mac, Ctrl K elsewhere.
const shortcutKeys = () => {
  const platform = (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ?? navigator.userAgent ?? '';
  return /mac|iphone|ipad/i.test(platform) ? '⌘K' : 'Ctrl K';
};

// Zone 1 of Foundry standalone (PRD §19): the search of the top bar. It finds a screen or an API of Microcks by its name
// and opens it. It decides nothing: the APIs are those GET /api/microcks/apis answers, read once it is first used.
export const useSearchViewModel = ({ api, labels, page, disabled = NONE_DISABLED, onScreen, onApi }: SearchViewModelInput): SearchViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [query, setQuery] = useState('');
  const [apis, setApis] = useState<ImportedApi[]>([]);
  const [chosen, setChosen] = useState(-1);
  const [focused, setFocused] = useState(false);
  const asked = useRef(false);
  const field = useRef<HTMLInputElement | null>(null);
  const results = useMemo(() => searchResults(label, query, apis, disabled), [label, query, apis, disabled]);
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

  const choose = (result: SearchResult<ImportedApi>) => {
    setQuery('');
    setChosen(-1);
    if (result.kind === 'screen') {
      onScreen(result.screen);
    } else {
      onApi(result.api);
    }
  };

  useEffect(() => {
    const shortcut = (event: globalThis.KeyboardEvent) => {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        field.current?.focus();
      }
    };
    page.addEventListener('keydown', shortcut);
    return () => page.removeEventListener('keydown', shortcut);
  }, [page]);

  return {
    label, query, results, chosen, keys, field,
    open: focused && query.trim() !== '',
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
