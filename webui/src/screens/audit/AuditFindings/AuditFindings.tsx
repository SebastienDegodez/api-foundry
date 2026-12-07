import { Fragment } from 'react';
import type { AuditViewModel } from '../useAuditViewModel';

export type AuditFindingsProps = {
  label: AuditViewModel['label'];
  findings: NonNullable<AuditViewModel['findings']>;
};

// The findings of the contract selected, each explained with its rule, and its SARIF report.
export const AuditFindings = ({ label, findings }: AuditFindingsProps) => (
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
          <tr key={finding.key} className={`finding ${finding.level.kind}`}>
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
);
