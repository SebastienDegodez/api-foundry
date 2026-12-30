// The divergences between the contracts and their traffic, with what the team decided of each: read together, and again on
// « Run comparison now », since Foundry compares each contract with its traffic when it is read. One that cannot be read
// says so, and leaves what was shown. The app reads them once for the figure of its navigation (when wanted, and again at
// each new round), and hands them to the screen.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { DivergenceFollowUps, FieldDivergenceList, FollowUp } from '../../shared/kernel/foundry';
import type { DivergencesGateway } from '../application/DivergencesGateway';
import { replaced } from '../application/followUp';
import { useOnChange } from '../../shared/useOnChange/useOnChange';

export type Divergences = {
  list: FieldDivergenceList | null;
  followUps: DivergenceFollowUps | null;
  failed: boolean;
  reread: () => void;
  // The follow-up of a divergence, as Foundry answers a decision.
  answered: (followUp: FollowUp) => void;
};

type Reading = Pick<Divergences, 'list' | 'followUps' | 'failed'>;
const UNREAD: Reading = { list: null, followUps: null, failed: false };

export function useDivergences(api: Pick<DivergencesGateway, 'fieldDivergences' | 'divergenceFollowUps'>, wanted: boolean, round: number): Divergences {
  const [reading, setReading] = useState(UNREAD);
  // Only the latest reading is shown: another API, another comparison or the end of the screen drops the ones before.
  const latest = useRef(0);
  const read = useCallback(() => {
    const mine = ++latest.current;
    void Promise.allSettled([api.fieldDivergences(), api.divergenceFollowUps()]).then(([list, followUps]) => {
      if (mine === latest.current) {
        setReading(last => ({
          list: list.status === 'fulfilled' ? list.value : last.list,
          followUps: followUps.status === 'fulfilled' ? followUps.value : last.followUps,
          failed: list.status === 'rejected' || followUps.status === 'rejected'
        }));
      }
    });
  }, [api]);
  useOnChange([api], () => setReading(UNREAD));
  useEffect(() => {
    if (!wanted) {
      return;
    }
    read();
    return () => {
      latest.current++;
    };
  }, [read, wanted, round]);
  const answered = useCallback((followUp: FollowUp) => setReading(last => ({ ...last, followUps: replaced(last.followUps, followUp) })), []);
  return { ...reading, reread: read, answered };
}
