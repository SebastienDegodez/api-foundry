import { useCallback, useEffect, useRef, useState } from 'react';
import type { AuditOverview } from '../shared/kernel/foundry';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';

export type Audits = {
  // Null until read, or when the reading failed.
  overview: AuditOverview | null;
  failed: boolean;
  // What the Quality screen read since: it replaces the first reading.
  audited: (read: AuditOverview) => void;
};

type Reading = Omit<Audits, 'audited'>;
const UNREAD: Reading = { overview: null, failed: false };

// The audits of the team space, for the figure beside « Quality » and for the Overview: read once (never for « #admin »), then
// as the Quality screen reads them; only the latest reading counts, so a slow first answer never overwrites what the screen
// showed since.
export function useAudits(api: FoundryApi, administration: boolean): Audits {
  const [reading, setReading] = useState(UNREAD);
  const auditing = useRef(0);
  const audited = useCallback((read: AuditOverview) => {
    auditing.current++;
    setReading({ overview: read, failed: false });
  }, []);
  useEffect(() => {
    if (administration) {
      return;
    }
    const mine = ++auditing.current;
    api.auditOverview().then(
      read => mine === auditing.current && setReading({ overview: read, failed: false }),
      () => mine === auditing.current && setReading({ overview: null, failed: true })
    );
    return () => {
      auditing.current++;
    };
  }, [api, administration]);
  return { ...reading, audited };
}
