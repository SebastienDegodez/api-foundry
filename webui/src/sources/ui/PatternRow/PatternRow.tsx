import type { PathPatternsViewModel } from '../usePathPatternsViewModel';

type Row = NonNullable<PathPatternsViewModel['table']>['rows'][number];

export type PatternRowProps = { label: PathPatternsViewModel['label']; row: Row };

// One path pattern: where the name of each parameter comes from, the paths observed, its status and its decisions.
export const PatternRow = ({ label, row }: PatternRowProps) => (
  <tr className="pattern" data-pattern={row.pattern}>
    <td><code className="path">{row.pattern}</code></td>
    <td>
      <div className="stack">
        {row.parameters.map(parameter => (
          <span key={parameter.key} className="origin"><code>{parameter.name}</code> {parameter.origin}</span>
        ))}
        {row.parameters.length === 0 ? <span className="origin muted">{label('ui.sources.patterns.fixed')}</span> : null}
      </div>
    </td>
    <td className="number calls">{row.calls}</td>
    <td>
      <div className="stack observed">
        {row.observed.map(path => <code key={path}>{path}</code>)}
      </div>
    </td>
    <td><span className={`status ${row.status.kind}`}>{row.status.text}</span></td>
    <td className="actions">
      {row.confirm ? (
        <button type="button" className="secondary small" disabled={row.confirm.disabled}
          aria-label={row.confirm.ariaLabel} ref={row.confirm.node} onClick={row.confirm.run}>
          {row.confirm.text}
        </button>
      ) : null}
      {' '}{row.correct ? (
        <button type="button" className="link" disabled={row.correct.disabled}
          aria-label={row.correct.ariaLabel} ref={row.correct.node} onClick={row.correct.run}>
          {row.correct.text}
        </button>
      ) : null}
    </td>
  </tr>
);
