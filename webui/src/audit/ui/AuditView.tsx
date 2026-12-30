import { AuditedContracts } from './AuditedContracts/AuditedContracts';
import { AuditFindings } from './AuditFindings/AuditFindings';
import { AuditHeading } from './AuditHeading/AuditHeading';
import { AuditNotices } from './AuditNotices/AuditNotices';
import { TypeFilter } from './TypeFilter/TypeFilter';
import type { AuditViewModel } from './useAuditViewModel';

export type AuditViewProps = { viewModel: AuditViewModel };

// The findings of the team's contracts (PRD §19, Audit des contrats): markup only, everything it shows comes ready from the ViewModel.
export const AuditView = ({ viewModel: vm }: AuditViewProps) => (
  <section id="audit" className={vm.reading ? 'reading' : undefined} aria-label={vm.label('ui.audit.findings')} aria-busy={vm.status === 'loading' ? 'true' : undefined}>
    <AuditHeading lastAudit={vm.lastAudit} ruleset={vm.ruleset} disabled={vm.disabled} run={vm.run} />
    <AuditNotices unreached={vm.unreached} unreadable={vm.unreadable} missing={vm.missing} notices={vm.notices} />
    <TypeFilter label={vm.label} types={vm.types} shown={vm.shown} />
    <div className="columns">
      <AuditedContracts label={vm.label} status={vm.status} contracts={vm.contracts} nodeOf={vm.nodeOf} />
      {vm.contract ? <AuditFindings label={vm.label} contract={vm.contract} backToList={vm.backToList} nodeOf={vm.nodeOf} /> : null}
    </div>
  </section>
);
