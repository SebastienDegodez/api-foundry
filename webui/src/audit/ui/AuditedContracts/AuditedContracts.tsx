import type { AuditViewModel } from '../useAuditViewModel';
import { LevelCounts } from '../LevelCounts/LevelCounts';

export type AuditedContractsProps = Pick<AuditViewModel, 'label' | 'status' | 'contracts' | 'nodeOf'>;

// The contracts audited, in Microcks and in git, each with what the filter leaves of its findings.
export const AuditedContracts = ({ label, status, contracts, nodeOf }: AuditedContractsProps) => (
  <section className="contracts" aria-label={label('ui.audit.contracts')}>
    <ul id="audited-contracts">
      {contracts.map(contract => (
        <li key={contract.key}>
          <button ref={nodeOf(contract.key)} type="button" aria-current={contract.selected ? 'true' : undefined} onClick={contract.open}>
            <span className="api">{contract.api}</span>
            {contract.source ? <span className="detail">{contract.source}</span> : null}
            <LevelCounts levels={contract.levels} none={label('ui.audit.found.none')} />
            {contract.types ? <span className="detail">{contract.types}</span> : null}
          </button>
        </li>
      ))}
      {contracts.length === 0 && status !== 'loading' ? <li className="empty">{label('ui.audit.none')}</li> : null}
    </ul>
  </section>
);
