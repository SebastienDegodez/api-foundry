import { Fragment, type ReactNode } from 'react';
import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type CorrectionDiffProps = {
  label: AuditCorrectionViewModel['label'];
  diff: AuditCorrectionViewModel['diff'];
  reasons: AuditCorrectionViewModel['reasons'];
  // The compatibility of the corrected contract, under the reasons.
  children: ReactNode;
};

// Zone 3: the diff of the file cut into hunks, then why each line changes, fixed or left as it is.
export const CorrectionDiff = ({ label, diff, reasons, children }: CorrectionDiffProps) => (
  <section className="card diff" aria-labelledby="correction-diff-heading">
    <h3 id="correction-diff-heading"><code>{diff.path}</code></h3>
    <pre id="correction-diff">
      {diff.hunks.map(hunk => (
        <Fragment key={hunk.key}>
          <div className="hunk">{hunk.header}</div>
          {hunk.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}
        </Fragment>
      ))}
    </pre>
    <h4>{label('ui.preview.why')}</h4>
    <ul id="correction-reasons">
      {reasons.map(why => (
        <li key={why.key} className={why.left ? 'left' : undefined}>
          <span className="message">{why.message}</span> <span className="where">{why.where}</span>{' '}
          <span className="outcome">{why.outcome}</span>
        </li>
      ))}
    </ul>
    {children}
  </section>
);
