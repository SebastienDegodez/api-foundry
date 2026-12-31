// What the contracts of the team space lack for an agent, that their audit does not tell. The app reads it once for the
// figure of its navigation (when wanted) and hands it to the screen, which reads it again once an audit ran, since that audit
// may now tell some of it. A reading that fails says so, and leaves what was shown.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { AgentFinding } from '../../../shared/kernel/foundry';
import { useOnChange } from '../../../shared/useOnChange/useOnChange';
import type { AgentFindingsGateway } from '../../application/AgentFindingsGateway';

export type AgentFindings = { list: AgentFinding[]; read: boolean; failed: boolean; reread: () => void };

type Reading = Omit<AgentFindings, 'reread'>;
const UNREAD: Reading = { list: [], read: false, failed: false };

export function useAgentFindings(api: AgentFindingsGateway, wanted: boolean): AgentFindings {
  const [reading, setReading] = useState(UNREAD);
  // Only the latest reading is shown: another API, another audit or the end of the screen drops the ones before.
  const latest = useRef(0);
  const reread = useCallback(() => {
    const mine = ++latest.current;
    const show = (next: (last: Reading) => Reading) => mine === latest.current && setReading(next);
    api.agentFindings().then(
      list => show(() => ({ list, read: true, failed: false })),
      () => show(last => ({ ...last, failed: true }))
    );
  }, [api]);
  useOnChange([api], () => setReading(UNREAD));
  useEffect(() => {
    if (!wanted) {
      return;
    }
    reread();
    return () => {
      latest.current++;
    };
  }, [reread, wanted]);
  return { ...reading, reread };
}
