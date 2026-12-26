import type { Label } from '../../../shared/kernel/labels';
import type { JoinViewModel } from '../useJoinViewModel/useJoinViewModel';
import './JoinableSpaceList.css';

export type JoinableSpaceListProps = { label: Label; list: NonNullable<JoinViewModel['list']>; address: string | null };

// The spaces the person has no role in: the name of each, where their request stands, and the one thing to do about it.
export const JoinableSpaceList = ({ label, list, address }: JoinableSpaceListProps) => (
  <section className="card spaces" aria-labelledby="join-spaces-title">
    <div className="heading">
      <h3 id="join-spaces-title" tabIndex={-1} ref={list.titleNode}>{label('ui.join.spaces')}</h3>
      {list.check ? <button type="button" className="secondary small" ref={list.checkNode} disabled={list.busy} onClick={list.check}>{label('ui.join.check')}</button> : null}
    </div>
    <p className="hint">{address}</p>
    {list.rows.length === 0 ? <p>{label('ui.join.empty')}</p> : (
      <ul aria-labelledby="join-spaces-title">
        {list.rows.map(row => (
          <li key={row.space}>
            <span className="name">{row.text}</span>
            {row.standingText ? <span className={`standing ${row.standing}`}>{row.standingText}</span> : null}
            {row.action && row.actionName ? (
              <button type="button" className={row.waiting ? 'secondary small' : 'primary small'} disabled={list.busy} aria-label={row.actionName}
                ref={row.actNode} onClick={row.act}>{row.action}</button>
            ) : null}
          </li>
        ))}
      </ul>
    )}
  </section>
);
