import { FindingItem } from '../FindingItem/FindingItem';
import { LevelCounts } from '../LevelCounts/LevelCounts';
import { FIX, TITLE, type AuditedContractView, type AuditViewModel } from '../useAuditViewModel';

export type AuditFindingsProps = Pick<AuditViewModel, 'label' | 'backToList' | 'nodeOf'> & { contract: AuditedContractView };

// The contract selected: what to do with it, then its findings under their type.
export const AuditFindings = ({ label, contract, backToList, nodeOf }: AuditFindingsProps) => (
  <section className="contract" aria-labelledby="findings-title">
    <button type="button" className="back" onClick={backToList}>{label('ui.audit.back')}</button>
    <div className="card">
      <header>
        <h3 id="findings-title" ref={nodeOf(TITLE)} tabIndex={-1}>{contract.title}</h3>
        <p className="origin">{contract.origin}</p>
        <LevelCounts levels={contract.levels} none={label('ui.audit.found.none')} />
        <div className="actions">
          {contract.fix ? (
            <button id="audit-fix" ref={nodeOf(FIX)} type="button" className="primary" disabled={contract.fix.disabled} onClick={contract.fix.open}>
              {contract.fix.text}
            </button>
          ) : null}
          {contract.sarif ? <a href={contract.sarif.address} data-download download>{label('ui.audit.sarif')}</a> : null}
        </div>
        {contract.sarif?.note ? <p className="origin">{contract.sarif.note}</p> : null}
        {contract.uncorrectable ? <p className="origin" role="status">{contract.uncorrectable}</p> : null}
      </header>
      {[...contract.groups, ...(contract.settled ? [contract.settled] : [])].map(group => (
        <section key={group.key} aria-labelledby={`findings-${group.key}`}>
          <h4 id={`findings-${group.key}`}>{group.title} <span>{group.count}</span></h4>
          <ul>
            {group.findings.map(finding => <FindingItem key={`${contract.key} ${finding.key}`} label={label} finding={finding} />)}
          </ul>
        </section>
      ))}
      {contract.clean ? <p className="clean">{contract.clean}</p> : null}
    </div>
  </section>
);
