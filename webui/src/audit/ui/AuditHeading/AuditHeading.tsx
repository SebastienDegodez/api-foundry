import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { AuditViewModel } from '../useAuditViewModel';

export type AuditHeadingProps = Pick<AuditViewModel, 'label' | 'lastAudit' | 'ruleset' | 'disabled' | 'run'>;

// The heading of the Audit screen: its title, the last audit with its ruleset and the rules it left out, and « Run audit ».
export const AuditHeading = ({ label, lastAudit, ruleset, disabled, run }: AuditHeadingProps) => (
  <header className="heading">
    <div>
      <h2>{label('ui.audit.title')}</h2>
      <p>{[lastAudit, ruleset].filter(Boolean).join(' · ')}</p>
      {disabled ? <p>{disabled}</p> : null}
    </div>
    <ChangeButton className="secondary" onClick={run.run} disabled={run.disabled}>{run.text}</ChangeButton>
  </header>
);
