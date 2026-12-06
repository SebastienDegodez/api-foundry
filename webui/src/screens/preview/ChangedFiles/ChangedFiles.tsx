import type { PreviewViewModel } from '../usePreviewViewModel';

export type ChangedFilesProps = PreviewViewModel['files'];

// Zone 2: the files that would leave, each with its status and its lines added and removed; one is selected.
export const ChangedFiles = ({ heading, rows }: ChangedFilesProps) => (
  <section className="card files" aria-labelledby="preview-files-heading">
    <h3 id="preview-files-heading">{heading}</h3>
    <ul id="preview-files" aria-labelledby="preview-files-heading">
      {rows.map(row => (
        <li key={row.path}>
          <button type="button" className="file" aria-pressed={row.pressed} onClick={row.select}>
            <code>{row.path}</code>
            {' '}<span className="file-line">
              <span className={`status ${row.status}`}>{row.statusText}</span>
              {' '}<span className="lines"><span className="added-count">{row.added}</span> <span className="removed-count">{row.removed}</span></span>
            </span>
          </button>
        </li>
      ))}
    </ul>
  </section>
);
