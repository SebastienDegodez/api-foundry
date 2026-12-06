import { Fragment } from 'react';
import type { AuditViewModel } from './useAuditViewModel';

export type AuditViewProps = { viewModel: AuditViewModel };

// The Audit screen (PRD §19, Audit des contrats): markup only, everything it shows comes ready from the ViewModel.
export const AuditView = ({ viewModel: vm }: AuditViewProps) => {
  const { label, findings, fix } = vm;
  return (
    <section id="audit" className="audit" aria-label={label('ui.tab.audit')} aria-busy={vm.status === 'loading' ? 'true' : undefined}>
      <header className="zone heading">
        <div className="intro">
          <h2>{label('ui.audit.title')}</h2>
          <p>{label('ui.audit.intro')}</p>
        </div>
        <div className="actions">
          <span id="ruleset" className="ruleset">{vm.ruleset}</span>
          {' '}{vm.disabled ? <span id="disabled-rules" className="disabled-rules" title={vm.disabled.title}>{vm.disabled.text}</span> : null}
          <button type="button" className="primary" onClick={vm.run.run} disabled={vm.run.disabled}>{vm.run.text}</button>
        </div>
      </header>

      <section className="zone card" aria-label={label('ui.audit.contracts')}>
        {vm.unreached.map(source => <p key={source.key} className="unreached" role="status">{source.text}</p>)}
        {vm.unreadable ? <p id="unreadable" className="unreached" role="status">{vm.unreadable}</p> : null}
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
            {vm.contracts.map(contract => (
              <tr key={contract.key} className={contract.selected ? 'selected' : undefined}>
                <td className="api-cell">
                  <span className="protocol">REST</span><span className="api">{contract.api}</span>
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
            {vm.contracts.length === 0 ? <tr><td colSpan={6} className="empty">{label('ui.audit.none')}</td></tr> : null}
          </tbody>
        </table>
        {vm.commonNote ? (
          <p className="common-note" role="note"><span className="common">{label('ui.ownership.commonChip')}</span> {vm.commonNote}</p>
        ) : null}
      </section>

      {findings ? (
        <div className={`columns${findings.alone ? ' alone' : ''}`}>
          <section id="findings" className="zone card findings" aria-labelledby="findings-title">
            <div className="findings-header">
              <h3 id="findings-title">{findings.title}</h3>
              <a className="sarif" href={findings.sarif} data-download download>{label('ui.audit.sarif')}</a>
            </div>
            <table>
              <thead>
                <tr>
                  <th scope="col">{label('ui.audit.column.rule')}</th>
                  <th scope="col">{label('ui.audit.column.where')}</th>
                  <th scope="col">{label('ui.audit.column.level')}</th>
                </tr>
              </thead>
              <tbody>
                {findings.rows.map(finding => (
                  <tr key={finding.key} className={finding.className}>
                    <td className="rule">
                      <span className="message">
                        {finding.message.map(part => (
                          <Fragment key={part.key}>{part.code ? <code>{part.text}</code> : part.text}</Fragment>
                        ))}
                      </span>
                      {' '}<span className="why">{finding.why}</span>
                    </td>
                    <td className="where">{finding.where.code ? <code>{finding.where.text}</code> : finding.where.text}</td>
                    <td className="level"><span className={`tally ${finding.level.kind}`}>{finding.level.text}</span></td>
                  </tr>
                ))}
                {findings.rows.length === 0 ? <tr><td colSpan={3} className="empty">{findings.clean}</td></tr> : null}
              </tbody>
            </table>
          </section>

          {fix ? (
            <section id="fix" className="zone card fix" aria-labelledby="fix-title">
              <h3 id="fix-title">{label('ui.correction.title')}</h3>
              <p className="intro">{label('ui.correction.intro')}</p>
              <fieldset>
                <legend className="hidden">{label('ui.correction.title')}</legend>
                <label className="option">
                  <input type="radio" name="fix" value="propose" defaultChecked />
                  {' '}<span><span className="choice">{label('ui.correction.propose')}</span> <span className="detail">{fix.summary}</span></span>
                </label>
                {' '}<label className="option unavailable">
                  <input type="radio" name="fix" value="recreate" disabled />
                  {' '}<span><span className="choice">{label('ui.correction.recreate')}</span> <span className="detail">{label('ui.correction.recreate.detail')}</span></span>
                </label>
              </fieldset>
              <button type="button" className="primary" disabled={fix.preview.disabled} onClick={fix.preview.open}>{label('ui.correction.preview')}</button>
              {fix.nothing ? <p className="hint" role="status">{label('ui.correction.nothing')}</p> : null}
              {fix.uncorrectable ? <p className="hint" role="status">{fix.uncorrectable}</p> : null}
            </section>
          ) : null}
        </div>
      ) : null}
    </section>
  );
};
