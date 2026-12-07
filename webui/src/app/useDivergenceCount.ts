import { useEffect, useState } from 'react';
import type { FieldDivergenceList } from '../shared/kernel/foundry';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import { divergenceRows } from '../divergences/application/divergences';

// The divergences of the contracts, the figure beside the Contract vs traffic entry standalone (the navigation grouped):
// read once when wanted, and again at each new round (a first launch recorded); only the latest reading counts. None is
// read inside a host page, which shows a row of tabs without figures, nor for « #admin ».
export function useDivergenceCount(api: FoundryApi, wanted: boolean, round: number): number {
  const [divergences, setDivergences] = useState<FieldDivergenceList | null>(null);
  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.fieldDivergences().then(
      read => current && setDivergences(read),
      () => current && setDivergences(null)
    );
    return () => {
      current = false;
    };
  }, [api, wanted, round]);
  return divergenceRows(divergences).length;
}
