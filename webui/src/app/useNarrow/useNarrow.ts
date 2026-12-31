import { useSyncExternalStore } from 'react';

// Under this width the menu of the team leaves the side of the page for a button of the top bar.
const NARROW = '(max-width: 1200px)';

const query = () => (typeof window.matchMedia === 'function' ? window.matchMedia(NARROW) : null);

const follow = (onChange: () => void) => {
  const width = query();
  width?.addEventListener('change', onChange);
  return () => width?.removeEventListener('change', onChange);
};

export const useNarrow = () => useSyncExternalStore(follow, () => query()?.matches ?? false);
