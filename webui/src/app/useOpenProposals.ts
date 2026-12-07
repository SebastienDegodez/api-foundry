import { useCallback, useEffect, useRef, useState } from 'react';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import type { OpenProposals } from '../shared/kernel/foundry';

export type OpenProposalsReading = {
  // What waits for a decision in the team space; null until read, or when the reading failed.
  open: OpenProposals | null;
  refreshOpen: () => void;
};

// What waits for a decision in the team space, read once (never for « #admin ») and again on each refreshOpen. Only the
// latest question counts: a slow older answer is dropped.
export function useOpenProposals(api: FoundryApi, administration: boolean): OpenProposalsReading {
  const [open, setOpen] = useState<OpenProposals | null>(null);
  const asking = useRef(0);
  const refreshOpen = useCallback(() => {
    const mine = ++asking.current;
    api.openProposals().then(
      read => mine === asking.current && setOpen(read),
      () => mine === asking.current && setOpen(null)
    );
  }, [api]);
  useEffect(() => {
    if (!administration) {
      refreshOpen();
    }
    return () => {
      asking.current++;
    };
  }, [refreshOpen, administration]);
  return { open, refreshOpen };
}
