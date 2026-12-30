import type { AuditViewModel } from '../useAuditViewModel';

export type AuditNoticesProps = Pick<AuditViewModel, 'unreached' | 'unreadable' | 'missing' | 'notices'>;

// What the audit could not reach or read, before what it found.
export const AuditNotices = ({ unreached, unreadable, missing, notices }: AuditNoticesProps) => (
  <div className="notices" role="status">
    {unreached.map(source => <p key={source.key}>{source.text}</p>)}
    {unreadable ? <p>{unreadable}</p> : null}
    {notices.map(notice => <p key={notice.key}>{notice.text}</p>)}
    {missing ? <p>{missing}</p> : null}
  </div>
);
