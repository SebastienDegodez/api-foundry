import type { PathPatternsViewModel } from './usePathPatternsViewModel';

export type PathPatternsViewProps = { viewModel: PathPatternsViewModel };

// The path patterns zone of the Sources screen (PRD §19, Sources, zone 2): markup only.
export const PathPatternsView = ({ viewModel: vm }: PathPatternsViewProps) => {
  const { label, table, journal } = vm;
  return (
    <section id="path-patterns" className="zone card" aria-labelledby="path-patterns-title">
      <div className="title-row">
        <h3 id="path-patterns-title" tabIndex={-1} ref={vm.titleNode}>{label('ui.sources.patterns')}</h3>
        {vm.algorithm ? <span className="algorithm">{vm.algorithm}</span> : null}
      </div>
      <p className="intro">{label('ui.sources.patterns.intro')}</p>
      {vm.unreached.map(source => (
        <p key={source.key} className="unreached" role="status">{source.text}</p>
      ))}
      {table ? (
        <>
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.sources.patterns.pattern')}</th>
                <th scope="col">{label('ui.sources.patterns.namedFrom')}</th>
                <th scope="col" className="number">{label('ui.sources.patterns.calls')}</th>
                <th scope="col">{label('ui.sources.patterns.observed')}</th>
                <th scope="col">{label('ui.sources.patterns.status')}</th>
                <th scope="col"><span className="hidden">{label('ui.sources.patterns.correct')}</span></th>
              </tr>
            </thead>
            <tbody>
              {table.rows.flatMap(row => [
                <tr key={row.key} className="pattern" data-pattern={row.pattern}>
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
                      <button type="button" className="secondary" disabled={row.confirm.disabled}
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
                </tr>,
                ...(row.correction ? [
                  <tr key={`${row.key} correction`} className="correction">
                    <td colSpan={6}>
                      <form onSubmit={row.correction.save}>
                        <label htmlFor="corrected-pattern">{row.correction.label}</label>
                        {' '}<input id="corrected-pattern" type="text" spellCheck={false} autoComplete="off"
                          value={row.correction.value} onChange={event => row.correction?.setValue(event.target.value)}
                          ref={row.correction.inputNode} />
                        <button type="submit" className="primary" disabled={row.correction.saveDisabled}>
                          {label('ui.sources.patterns.save')}
                        </button>
                        {' '}<button type="button" className="secondary" onClick={row.correction.cancel}>
                          {label('ui.sources.patterns.cancel')}
                        </button>
                        <p className="hint">{label('ui.sources.patterns.correctHint')}</p>
                      </form>
                    </td>
                  </tr>
                ] : [])
              ])}
            </tbody>
          </table>
          {table.hidden ? <p id="patterns-hidden" className="muted">{table.hidden}</p> : null}
        </>
      ) : null}
      {vm.none ? <p className="muted">{label('ui.sources.patterns.none')}</p> : null}
      {journal ? (
        <>
          <h4>{label('ui.sources.patterns.journal')}</h4>
          <ul id="path-decisions" className="journal">
            {journal.rows.map(row => (
              <li key={row.key}>
                <span>{row.text}</span>
                {' '}<time dateTime={row.datetime}>{row.time}</time>
              </li>
            ))}
            {journal.rows.length === 0 ? <li className="muted">{label('ui.sources.patterns.journal.none')}</li> : null}
          </ul>
        </>
      ) : null}
    </section>
  );
};
