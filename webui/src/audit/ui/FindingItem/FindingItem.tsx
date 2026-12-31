import { Fragment, useId, useState } from 'react';
import { Chevron } from '../../../shared/Chevron/Chevron';
import type { AuditViewModel, FindingRow } from '../useAuditViewModel';

export type FindingItemProps = { label: AuditViewModel['label']; finding: FindingRow };

// One finding, a line that opens on why it matters, its places when it has several, and the rule with its version; and, for one the person decides about, the way there.
export const FindingItem = ({ label, finding }: FindingItemProps) => {
  const [open, setOpen] = useState(false);
  const explanation = useId();
  return (
    <li className="finding">
      <button ref={finding.node} type="button" className="line" aria-expanded={open} aria-controls={explanation} onClick={() => setOpen(!open)}>
        <Chevron />
        <span className="message">
          {finding.message.map(part => <Fragment key={part.key}>{part.code ? <code>{part.text}</code> : part.text}</Fragment>)}
        </span>{' '}
        {finding.where.text ? <span className="where">{finding.where.code ? <code>{finding.where.text}</code> : finding.where.text}</span> : null}{' '}
        <strong className={finding.level.kind}>{finding.level.text}</strong>
      </button>
      <div id={explanation} className="explanation" hidden={!open}>
        <p>{finding.why}</p>
        {finding.places.length > 0 ? (
          <>
            <p>{label('ui.audit.places')}</p>
            <ul>{finding.places.map(place => <li key={place.key}><code>{place.site}</code></li>)}</ul>
          </>
        ) : null}
        {finding.notes.map(note => <p key={note.key}>{note.text}</p>)}
        <p className="rule">{finding.rule}</p>
        {finding.action ? (
          <button type="button" className="secondary" aria-label={finding.action.ariaLabel} onClick={finding.action.open}>{finding.action.text}</button>
        ) : null}
      </div>
    </li>
  );
};
