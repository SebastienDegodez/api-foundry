import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { AuditViewModel } from '../useAuditViewModel';

export type AuditedContractsProps = Pick<AuditViewModel, 'label' | 'unreached' | 'unreadable' | 'contracts' | 'commonNote'>;

// The contracts audited, in Microcks and in git, with their errors and warnings; the sources not reached come first.
export const AuditedContracts = ({ label, unreached, unreadable, contracts, commonNote }: AuditedContractsProps) => (
  <section className="zone card" aria-label={label('ui.audit.contracts')}>
    {unreached.map(source => <p key={source.key} className="unreached" role="status">{source.text}</p>)}
    {unreadable ? <p id="unreadable" className="unreached" role="status">{unreadable}</p> : null}
    <table id="audited-contracts">
      <thead>
        <tr>
          <th scope="col">{label('ui.audit.column.api')}</th>
          <th scope="col">{label('ui.audit.column.source')}</th>
          <th scope="col">{label('ui.audit.column.errors')}</th>
          <th scope="col">{label('ui.audit.column.warnings')}</th>
          <th scope="col">{label('ui.audit.column.lastAudit')}</th>
          <th scope="col"><span className="hidden">{label('ui.audit.column.action')}</span></th>
        </tr>
      </thead>
      <tbody>
        {contracts.map(contract => (
          <tr key={contract.key} className={contract.selected ? 'selected' : undefined}>
            <td className="api-cell">
              <ApiChip name={contract.api} />
              {contract.common ? <span className="common" role="note" title={contract.common.title}>{label('ui.ownership.commonChip')}</span> : null}
            </td>
            <td className="source" title={contract.source.title}>{contract.source.text}</td>
            <td className="errors"><span className={`tally ${contract.errors.kind}`}>{contract.errors.text}</span></td>
            <td className="warnings"><span className={`tally ${contract.warnings.kind}`}>{contract.warnings.text}</span></td>
            <td className="when">{contract.when}</td>
            <td className="action">
              {contract.action.selected ? (
                <strong>{contract.action.text}</strong>
              ) : (
                <a href={contract.action.href} aria-label={contract.action.ariaLabel} onClick={contract.action.open}>{contract.action.text}</a>
              )}
            </td>
          </tr>
        ))}
        {contracts.length === 0 ? <tr><td colSpan={6} className="empty">{label('ui.audit.none')}</td></tr> : null}
      </tbody>
    </table>
    {commonNote ? (
      <p className="common-note" role="note"><span className="common">{label('ui.ownership.commonChip')}</span> {commonNote}</p>
    ) : null}
  </section>
);
