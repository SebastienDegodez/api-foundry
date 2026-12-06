import type { ContextViewModel } from './useContextViewModel';

export type ContextViewProps = { viewModel: ContextViewModel };

// The Context screen (PRD §19, Contexte): markup only, everything it shows comes ready from the ViewModel.
export const ContextView = ({ viewModel: vm }: ContextViewProps) => {
  const { label, algorithms, rules, zones, change } = vm;
  return (
    <section id="context" className="context" aria-labelledby="context-heading">
      <div className="zone-header">
        <h2 id="context-heading">{label('ui.context')}</h2>
        <p>{label('ui.context.intro')}</p>
      </div>

      {algorithms ? (
        <section id="algorithms" className="card algorithms" aria-labelledby="algorithms-heading">
          <h3 id="algorithms-heading">{label('ui.context.algorithms.title')}</h3>
          <p className="intro">{label('ui.context.algorithms.intro')}</p>
          <table aria-labelledby="algorithms-heading">
            <thead>
              <tr>
                <th scope="col">{label('ui.context.algorithms.column.algorithm')}</th>
                <th scope="col">{label('ui.context.algorithms.column.what')}</th>
                <th scope="col">{label('ui.context.algorithms.column.version')}</th>
                <th scope="col">{label('ui.context.algorithms.column.on')}</th>
              </tr>
            </thead>
            <tbody>
              {algorithms.rows.map(row => (
                <tr key={row.key} className={row.className}>
                  <td className="rule-name"><code>{row.algorithm}</code></td>
                  <td>{row.description}</td>
                  <td className="version">{row.version}</td>
                  <td className="level">
                    <input type="checkbox" checked={row.checked} disabled aria-label={row.ariaLabel} />
                    {' '}<span className={`state ${row.stateClass}`}>{row.stateText}</span>
                  </td>
                </tr>
              ))}
              {algorithms.rows.length === 0 ? (
                <tr><td colSpan={4} className="empty">{label('ui.context.algorithms.none')}</td></tr>
              ) : null}
            </tbody>
          </table>
          {algorithms.warnings.length > 0 ? (
            <ul id="algorithm-warnings" className="warnings" role="status">
              {algorithms.warnings.map(warning => <li key={warning.key} className="warning">{warning.text}</li>)}
            </ul>
          ) : null}
        </section>
      ) : null}

      {rules ? (
        <section id="audit-rules" className="card rules" aria-labelledby="rules-heading">
          <div className="rules-header">
            <h3 id="rules-heading">{label('ui.context.rules.title')}</h3>
            <span className="ruleset">{rules.ruleset}</span>
          </div>
          <p className="intro">{label('ui.context.rules.intro')}</p>
          <table aria-labelledby="rules-heading">
            <thead>
              <tr>
                <th scope="col">{label('ui.context.rules.column.rule')}</th>
                <th scope="col">{label('ui.context.rules.column.what')}</th>
                <th scope="col">{label('ui.context.rules.column.version')}</th>
                <th scope="col">{label('ui.context.rules.column.level')}</th>
              </tr>
            </thead>
            <tbody>
              {rules.rows.map(row => (
                <tr key={row.key} className={`rule ${row.setting}`}>
                  <td className="rule-name"><code>{row.rule}</code></td>
                  <td>{row.title}</td>
                  <td className="version">{row.version}</td>
                  <td className="level"><span className={`setting ${row.setting}`}>{row.mark} {row.levelText}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      ) : null}

      {zones ? (
        <div className="columns">
          <section className="card" aria-labelledby="dictionaries-heading">
            <h3 id="dictionaries-heading">{label('ui.context.dictionaries')}</h3>
            <table id="dictionaries" aria-labelledby="dictionaries-heading">
              <thead>
                <tr>
                  <th scope="col">{label('ui.context.dictionary')}</th>
                  <th scope="col">{label('ui.context.fields')}</th>
                  <th scope="col">{label('ui.context.values')}</th>
                  <th scope="col"><span className="hidden">{label('ui.context.edit')}</span></th>
                </tr>
              </thead>
              <tbody>
                {zones.dictionaries.rows.map(row => (
                  <tr key={row.name} className={row.selected ? 'selected' : undefined}>
                    <td className="name"><code>{row.name}</code></td>
                    <td className="field"><code>{row.field}</code></td>
                    <td className="values">{row.values}</td>
                    <td className="edit">
                      <button type="button" aria-label={row.ariaLabel} aria-pressed={row.pressed} onClick={row.edit}>{label('ui.context.edit')}</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {zones.dictionaries.editor ? (
              <div className="editor">
                <label htmlFor="dictionary-text">{zones.dictionaries.editor.heading}</label>
                <textarea id="dictionary-text" rows={10} spellCheck={false} value={zones.dictionaries.editor.text} disabled={zones.dictionaries.editor.disabled}
                  onChange={event => zones.dictionaries.editor?.setText(event.target.value)} />
                <p className="hint">{label('ui.context.contentHint')}</p>
                <div className="buttons">
                  <button type="button" className="primary" disabled={zones.dictionaries.editor.disabled} onClick={zones.dictionaries.editor.preview}>{label('ui.context.previewPullRequest')}</button>
                  {' '}<button type="button" disabled={zones.dictionaries.editor.disabled} onClick={zones.dictionaries.editor.cancel}>{label('ui.context.cancel')}</button>
                </div>
                {zones.dictionaries.editor.refused ? <p className="refused" role="alert">{zones.dictionaries.editor.refused}</p> : null}
                {zones.dictionaries.editor.flags.length ? (
                  <ul className="flags" role="status" aria-label={label('ui.context.flags')}>
                    {zones.dictionaries.editor.flags.map((message, index) => <li key={index}>{message}</li>)}
                  </ul>
                ) : null}
              </div>
            ) : null}
          </section>

          <section id="memory" className="card" aria-labelledby="memory-heading">
            <h3 id="memory-heading">{label('ui.context.memory')}</h3>
            <span className="hybrid">{label('ui.context.memory.hybrid')}</span>
            <p className="hint">{label('ui.context.memory.intro')}</p>
            {zones.memory.learned ? (
              <>
                {zones.memory.learned.rows.length ? (
                  <table id="memory-values" aria-labelledby="memory-heading">
                    <thead>
                      <tr>
                        <th scope="col">{label('ui.context.memory.field')}</th>
                        <th scope="col">{label('ui.context.memory.value')}</th>
                        <th scope="col">{label('ui.context.memory.seen')}</th>
                        <th scope="col"><span className="hidden">{label('ui.context.memory.promote')}</span></th>
                      </tr>
                    </thead>
                    <tbody>
                      {zones.memory.learned.rows.map(row => (
                        <tr key={row.key}>
                          <td className="field"><code>{row.field}</code></td>
                          <td className="learned"><code>{row.value}</code></td>
                          <td className="seen">{row.seen}</td>
                          <td className="actions">
                            <button type="button" aria-label={row.promoteLabel} onClick={row.promote}>{label('ui.context.memory.promote')}</button>
                            {' '}<button type="button" aria-label={row.discardLabel} onClick={row.discard}>{label('ui.context.memory.discard')}</button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                ) : (
                  <p className="hint">{zones.memory.learned.none}</p>
                )}
                {zones.memory.learned.promoted ? <p className="hint promoted">{zones.memory.learned.promoted}</p> : null}
              </>
            ) : null}
            {zones.memory.traffic ? (
              <>
                <h4 id="traffic-heading">{label('ui.context.traffic')}</h4>
                {zones.memory.traffic.rows.length ? (
                  <table id="traffic-values" aria-labelledby="traffic-heading">
                    <thead>
                      <tr>
                        <th scope="col">{label('ui.context.memory.field')}</th>
                        <th scope="col">{label('ui.context.traffic.value')}</th>
                        <th scope="col">{label('ui.context.memory.seen')}</th>
                        <th scope="col">{label('ui.context.traffic.dictionary')}</th>
                        <th scope="col"><span className="hidden">{label('ui.context.memory.promote')}</span></th>
                      </tr>
                    </thead>
                    <tbody>
                      {zones.memory.traffic.rows.map(row => (
                        <tr key={row.key}>
                          <td className="field"><code>{row.field}</code></td>
                          <td className="learned"><code>{row.value}</code></td>
                          <td className="seen">{row.seen}</td>
                          <td className="dictionary"><code>{row.dictionary}</code></td>
                          <td className="actions">
                            <button type="button" aria-label={row.promoteLabel} onClick={row.promote}>{label('ui.context.memory.promote')}</button>
                            {' '}<button type="button" aria-label={row.discardLabel} onClick={row.discard}>{label('ui.context.memory.discard')}</button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                ) : (
                  <p className="hint">{zones.memory.traffic.none}</p>
                )}
              </>
            ) : null}
            {zones.memory.note ? <p className="noted" role="status">{zones.memory.note}</p> : null}
            {zones.memory.refused ? <p className="refused" role="alert">{zones.memory.refused}</p> : null}
          </section>

          <section id="skills" className="card" aria-labelledby="skills-heading">
            <h3 id="skills-heading">{label('ui.context.skills')}</h3>
            <p className="hint">
              {label('ui.context.skills.intro')} {label('ui.context.skills.throughAi')}
              {zones.skills.noAi ? <> <strong>{label('ui.context.skills.noAi')}</strong></> : null}
            </p>
            {zones.skills.list ? (
              <>
                {zones.skills.list.rows.length ? (
                  <table id="team-skills" aria-labelledby="skills-heading">
                    <thead>
                      <tr>
                        <th scope="col">{label('ui.context.skills.skill')}</th>
                        <th scope="col">{label('ui.context.skills.from')}</th>
                        <th scope="col">{label('ui.context.skills.effect')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {zones.skills.list.rows.map(row => (
                        <tr key={row.key}>
                          <td className="skill-name">
                            <code>{row.name}</code>
                            {row.agent ? <span className="kind">{label('ui.context.skills.agent')}</span> : null}
                          </td>
                          <td>
                            {row.origin}
                            {row.commit ? <><br /><code className="commit" title={row.commitTitle}>{row.commit}</code></> : null}
                          </td>
                          <td>{row.description}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                ) : (
                  <p className="hint">{label('ui.context.skills.none')}</p>
                )}
                {zones.skills.list.refused.length ? (
                  <>
                    <h4 className="refused-heading">{label('ui.context.skills.refused')}</h4>
                    <ul id="refused-skills" className="refused-skills">
                      {zones.skills.list.refused.map(row => (
                        <li key={row.key}>
                          <span className="origin">{row.origin}</span> <code>{row.file}</code> <span className="reason">{row.reason}</span>
                        </li>
                      ))}
                    </ul>
                  </>
                ) : null}
              </>
            ) : null}
          </section>

          <section id="ai-optional" className="card" aria-labelledby="ai-heading">
            <h3 id="ai-heading">{label('ui.context.ai')}</h3>
            <p className="hint">
              {label('ui.context.ai.intro')} {label('ui.context.ai.administered')}{' '}
              {' '}<a href={zones.ai.administration.href} onClick={zones.ai.administration.open}>{label('ui.context.ai.administration')}</a>
              {label('ui.context.ai.administeredAfter')}
            </p>
            {zones.ai.engines ? (
              <>
                <table id="ai-engines" aria-labelledby="ai-heading">
                  <thead>
                    <tr>
                      <th scope="col">{label('ui.context.ai.engine')}</th>
                      <th scope="col">{label('ui.context.ai.forThisSpace')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {zones.ai.engines.rows.map(row => (
                      <tr key={row.key} className={row.used ? 'used' : undefined}>
                        <td>
                          {row.name}
                          {row.model ? <><br /><code className="model">{row.model}</code></> : null}
                        </td>
                        <td>
                          <label className="use"><input type="radio" name="ai-engine" checked={row.used} disabled /> {row.useText}</label>
                          {row.noneHint ? <> <span className="hint">{label('ui.context.ai.noneHint')}</span></> : null}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
                <p className="hint">{label('ui.context.ai.choose')}</p>
              </>
            ) : null}
            <section className="threshold" aria-labelledby="threshold-heading">
              <h4 id="threshold-heading">{label('ui.context.threshold')}</h4>
              <div className="slider">
                <label className="hidden" htmlFor="threshold">{label('ui.context.threshold')}</label>
                {' '}<input id="threshold" type="range" min="0" max="1" step="0.01" value={zones.ai.threshold.value} disabled={zones.ai.threshold.disabled}
                  onChange={event => zones.ai.threshold.setValue(event.target.value)} />
                <output htmlFor="threshold">{zones.ai.threshold.output}</output>
              </div>
              {zones.ai.threshold.invalid ? <p className="refused" role="alert">{zones.ai.threshold.invalid}</p> : null}
              <p className="hint">{label('ui.context.thresholdHint')}</p>
              <button type="button" className="primary" disabled={zones.ai.threshold.disabled} onClick={zones.ai.threshold.preview}>{label('ui.context.previewPullRequest')}</button>
              {zones.ai.threshold.refused ? <p className="refused" role="alert">{zones.ai.threshold.refused}</p> : null}
            </section>
          </section>
        </div>
      ) : null}

      {change ? (
        <section className="change" aria-labelledby="change-heading">
          <div className="zone-header">
            <h3 id="change-heading">{label('ui.context.preview')}</h3>
            <p>{label('ui.context.previewIntro')}</p>
          </div>
          <div className="chips">
            {change.chips.target ? <span className="chip">{label('ui.context.target')} <code>{change.chips.target}</code></span> : null}
            <span className="chip">{label('ui.context.base')} <code>{change.chips.base}</code></span>
            {' '}<span className="chip">{label('ui.context.branch')} <code>{change.chips.branch}</code></span>
          </div>
          <div className="top">
            <section className="card" aria-labelledby="change-files-heading">
              <h4 id="change-files-heading">{label('ui.preview.files', 1)}</h4>
              <div className="file">
                <code>{change.file.path}</code>
                {' '}<span className="file-line">
                  <span className="status">{label('ui.preview.file.modified')}</span>
                  {' '}<span className="lines"><span className="added-count">{change.file.added}</span> <span className="removed-count">{change.file.removed}</span></span>
                </span>
              </div>
            </section>
            <section className="card diff" aria-labelledby="change-diff-heading">
              <h4 id="change-diff-heading"><code>{change.diff.path}</code></h4>
              <pre id="change-diff">{change.diff.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}</pre>
            </section>
          </div>
          <section className="card pull-request" aria-labelledby="change-pull-request-heading">
            <h4 id="change-pull-request-heading">{label('ui.preview.pullRequest')}</h4>
            <label htmlFor="change-title">{label('ui.preview.title')}</label>
            {' '}<input id="change-title" type="text" readOnly value={change.pullRequest.title} />
            {' '}<label htmlFor="change-body">{label('ui.preview.description')}</label>
            <textarea id="change-body" rows={change.pullRequest.bodyRows} readOnly value={change.pullRequest.body} />
            {change.pullRequest.flags.length ? (
              <ul id="change-flags" className="flags" aria-label={label('ui.context.flags')}>
                {change.pullRequest.flags.map((message, index) => <li key={index}>{message}</li>)}
              </ul>
            ) : null}
            {change.pullRequest.target ? (
              <div className="target">
                <div>
                  <label htmlFor="change-target">{label('ui.context.target')}</label>
                  {' '}<select className="foundry-select" id="change-target" value={change.pullRequest.target.value}
                    onChange={event => change.pullRequest.target?.choose(event.target.value)}>
                    {change.pullRequest.target.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
                  </select>
                </div>
                <div>
                  <label htmlFor="change-base">{label('ui.context.base')}</label>
                  {' '}<input id="change-base" type="text" value={change.pullRequest.target.base}
                    onChange={event => change.pullRequest.target?.setBase(event.target.value)} />
                </div>
                <button type="button" className="primary" disabled={change.pullRequest.target.disabled}
                  onClick={change.pullRequest.target.open}>{change.pullRequest.target.openText}</button>
              </div>
            ) : (
              <p className="hint">{label('ui.context.noRepository')}</p>
            )}
            {change.pullRequest.refused ? <p className="refused" role="alert">{change.pullRequest.refused}</p> : null}
            {change.pullRequest.opened ? (
              <p className="opened" role="status">
                {label('ui.context.opened')} <a href={change.pullRequest.opened.address} target="_blank" rel="noopener">{change.pullRequest.opened.address}</a>
              </p>
            ) : null}
          </section>
        </section>
      ) : null}
    </section>
  );
};
