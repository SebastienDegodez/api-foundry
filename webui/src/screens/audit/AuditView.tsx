import { AuditedContracts } from './AuditedContracts/AuditedContracts';
import { AuditFindings } from './AuditFindings/AuditFindings';
import { AuditHeading } from './AuditHeading/AuditHeading';
import { FixPanel } from './FixPanel/FixPanel';
import type { AuditViewModel } from './useAuditViewModel';

export type AuditViewProps = { viewModel: AuditViewModel };

// The Audit screen (PRD §19, Audit des contrats): markup only, everything it shows comes ready from the ViewModel.
export const AuditView = ({ viewModel: vm }: AuditViewProps) => {
  const { label, findings, fix } = vm;
  return (
    <section id="audit" className="audit" aria-label={label('ui.tab.audit')} aria-busy={vm.status === 'loading' ? 'true' : undefined}>
      <AuditHeading label={label} ruleset={vm.ruleset} disabled={vm.disabled} run={vm.run} />
      <AuditedContracts label={label} unreached={vm.unreached} unreadable={vm.unreadable} contracts={vm.contracts} commonNote={vm.commonNote} />
      {findings ? (
        <div className={`columns${findings.alone ? ' alone' : ''}`}>
          <AuditFindings label={label} findings={findings} />
          {fix ? <FixPanel label={label} fix={fix} /> : null}
        </div>
      ) : null}
    </section>
  );
};
