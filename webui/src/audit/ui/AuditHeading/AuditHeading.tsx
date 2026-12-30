import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { AuditViewModel } from '../useAuditViewModel';

export type AuditHeadingProps = Pick<AuditViewModel, 'lastAudit' | 'ruleset' | 'disabled' | 'run'>;

// Above the findings: the last audit with its ruleset and the rules it left out, and « Run audit ».
export const AuditHeading = ({ lastAudit, ruleset, disabled, run }: AuditHeadingProps) => (
  <header className="heading">
    <div>
      <p>{[lastAudit, ruleset].filter(Boolean).join(' · ')}</p>
      {disabled ? <p>{disabled}</p> : null}
    </div>
    <ChangeButton className="secondary" onClick={run.run} disabled={run.disabled}>{run.text}</ChangeButton>
  </header>
);
