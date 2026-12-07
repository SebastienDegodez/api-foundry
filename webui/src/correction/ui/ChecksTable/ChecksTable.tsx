import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type ChecksTableProps = { label: AuditCorrectionViewModel['label']; checks: AuditCorrectionViewModel['checks'] };

// Zone 5: the checks run on the fixed contract and the pull request text, each with its outcome and its findings.
export const ChecksTable = ({ label, checks }: ChecksTableProps) => (
  <section className="card checks" aria-labelledby="correction-checks-heading">
    <h3 id="correction-checks-heading">{label('ui.correction.checks')}</h3>
    <table id="correction-checks" aria-labelledby="correction-checks-heading">
      <thead>
        <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
      </thead>
      <tbody>
        {checks.map(check => (
          <tr key={check.check} className={check.outcome}>
            <td>
              {check.name}
              {check.findings.map((finding, index) => <p key={index} className="finding">{finding}</p>)}
            </td>
            <td className="outcome">{check.outcomeText}</td>
          </tr>
        ))}
      </tbody>
    </table>
    <p className="hint">{label('ui.correction.checks.hint')}</p>
  </section>
);
