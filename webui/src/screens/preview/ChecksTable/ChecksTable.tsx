import type { PreviewViewModel } from '../usePreviewViewModel';

export type ChecksTableProps = { label: PreviewViewModel['label']; checks: PreviewViewModel['checks'] };

// Zone 5: the checks run on the files, each with its outcome and its findings, failing then flagging.
export const ChecksTable = ({ label, checks }: ChecksTableProps) => (
  <section className="card" aria-labelledby="preview-checks-heading">
    <h3 id="preview-checks-heading">{label('ui.preview.checks')}</h3>
    <table id="preview-checks" aria-labelledby="preview-checks-heading">
      <thead>
        <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
      </thead>
      <tbody>
        {checks.map(check => (
          <tr key={check.key} className={check.outcome}>
            <td>
              {check.name}
              {check.failing.map((finding, index) => <p key={`failing ${index}`} className="finding failed">{finding}</p>)}
              {check.flagging.map((finding, index) => <p key={`flagging ${index}`} className="finding flagged">{finding}</p>)}
            </td>
            <td className="outcome">
              {check.outcomeText}
              {check.count ? <span className="count">{check.count}</span> : null}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
    <p className="hint">{label('ui.preview.sameInCli')}</p>
  </section>
);
