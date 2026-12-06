import type { PreviewViewModel } from '../usePreviewViewModel';

export type DiffCardProps = { diff: PreviewViewModel['diff']; changes: PreviewViewModel['changes'] };

// Zone 3: the diff of the selected file, then why each change was made and how far it breaks.
export const DiffCard = ({ diff, changes }: DiffCardProps) => (
  <section className="card diff" aria-labelledby="preview-diff-heading">
    <h3 id="preview-diff-heading"><code>{diff.path}</code></h3>
    <pre id="preview-diff">{diff.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}</pre>
    <h4>{changes.heading}</h4>
    <ul id="preview-changes">
      {changes.rows.map(row => (
        <li key={row.key}>{row.text} <span className={`severity ${row.severity}`}>{row.severityText}</span></li>
      ))}
    </ul>
  </section>
);
