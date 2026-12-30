import type { AuditViewModel } from '../useAuditViewModel';

export type AuditNoticesProps = Pick<AuditViewModel, 'unreached' | 'unreadable' | 'missing'>;

// What the audit could not reach or read, before what it found.
export const AuditNotices = ({ unreached, unreadable, missing }: AuditNoticesProps) => (
  <div className="notices" role="status">
    {unreached.map(source => <p key={source.key}>{source.text}</p>)}
    {unreadable ? <p>{unreadable}</p> : null}
    {missing ? <p>{missing}</p> : null}
  </div>
);
