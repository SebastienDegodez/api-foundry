import { useCallback, useEffect, useRef, useState } from 'react';
import type { AuditOverview } from '../shared/kernel/foundry';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import { auditCount } from '../audit/application/audit';

export type AuditCount = {
  // The figure beside the Audit entry; undefined while no audited contract is known.
  count: number | undefined;
  // What the Quality screen read since: it replaces the first reading.
  audited: (read: AuditOverview) => void;
};

// The audits of the team space, the figure beside the Audit entry: read once (never for « #admin »), then as the Audit
// screen reads them; only the latest reading counts, so a slow first answer never overwrites what the screen showed since.
export function useAuditCount(api: FoundryApi, administration: boolean): AuditCount {
  const [audits, setAudits] = useState<AuditOverview | null>(null);
  const auditing = useRef(0);
  const audited = useCallback((read: AuditOverview) => {
    auditing.current++;
    setAudits(read);
  }, []);
  useEffect(() => {
    if (administration) {
      return;
    }
    const mine = ++auditing.current;
    api.auditOverview().then(
      read => mine === auditing.current && setAudits(read),
      () => mine === auditing.current && setAudits(null)
    );
    return () => {
      auditing.current++;
    };
  }, [api, administration]);
  return { count: audits?.contracts.length ? auditCount(audits) : undefined, audited };
}
