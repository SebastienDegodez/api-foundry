import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { AuditViewModel } from '../useAuditViewModel';

export type AuditHeadingProps = Pick<AuditViewModel, 'label' | 'ruleset' | 'disabled' | 'run'>;

// The heading of the Audit screen: its title, the ruleset of the last audit, the rules it disabled and « Run audit ».
export const AuditHeading = ({ label, ruleset, disabled, run }: AuditHeadingProps) => (
  <header className="zone heading">
    <div className="intro">
      <h2>{label('ui.audit.title')}</h2>
      <p>{label('ui.audit.intro')}</p>
    </div>
    <div className="actions">
      <span id="ruleset" className="ruleset">{ruleset}</span>
      {' '}{disabled ? <span id="disabled-rules" className="disabled-rules" title={disabled.title}>{disabled.text}</span> : null}
      <ChangeButton className="primary" onClick={run.run} disabled={run.disabled}>{run.text}</ChangeButton>
    </div>
  </header>
);
