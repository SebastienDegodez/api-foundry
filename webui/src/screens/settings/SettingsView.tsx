// The Settings screen (PRD §19), zones 1 to 6: markup only, every text and condition comes from the ViewModel.
import type { SettingsViewModel } from './useSettingsViewModel';

export type SettingsViewProps = { viewModel: SettingsViewModel };

export function SettingsView({ viewModel: vm }: SettingsViewProps) {
  const { label, divergences, outputs, language, retention, microcks, change } = vm;
  return (
    <section id="settings" className="settings" aria-labelledby="settings-title">
      <header className="heading">
        <div>
          <h2 id="settings-title">{label('ui.settings.heading')}</h2>
          <p>{vm.intro}</p>
        </div>
        <div className="save">
          <button type="button" className="primary" onClick={vm.save.run} disabled={vm.save.disabled}>
            {label('ui.settings.save')}
          </button>
          {vm.save.unchanged ? <p className="hint" role="status">{vm.save.unchanged}</p> : null}
        </div>
      </header>

      <div className="zones">
        <section id="divergence-handling" className="card" aria-labelledby="divergence-handling-title">
          <h3 id="divergence-handling-title">{label('ui.settings.divergences')}</h3>
          <p className="intro">{label('ui.settings.divergences.intro')}</p>
          {divergences ? (
            <>
              <fieldset>
                <legend className="hidden">{label('ui.settings.divergences')}</legend>
                {divergences.modes.map(mode => (
                  <label key={mode.mode} className="mode">
                    <input type="radio" name="divergence-mode" value={mode.mode} checked={mode.checked} disabled readOnly aria-describedby={mode.hintId} />
                    {' '}<span>
                      <span className="name">{mode.name}</span> <span id={mode.hintId} className="hint">{mode.hint}</span>
                    </span>
                  </label>
                ))}
              </fieldset>

              <div className="scroll">
                <table id="divergence-overrides">
                  <thead>
                    <tr><th scope="col">{label('ui.settings.api')}</th><th scope="col">{label('ui.settings.override')}</th></tr>
                  </thead>
                  <tbody>
                    {divergences.overrides.map(override => (
                      <tr key={override.key}>
                        <td><code className="api">{override.api}</code></td>
                        <td>{override.mode}</td>
                      </tr>
                    ))}
                    {divergences.noOverride ? <tr><td colSpan={2} className="muted">{divergences.noOverride}</td></tr> : null}
                  </tbody>
                </table>
              </div>

              <p id="divergence-update"><span className="key">{label('ui.settings.update')}</span> {divergences.update}</p>

              <div className="scroll">
                <table id="divergence-rules">
                  <thead>
                    <tr><th scope="col">{label('ui.settings.rule')}</th><th scope="col">{label('ui.settings.treatment')}</th></tr>
                  </thead>
                  <tbody>
                    {divergences.rules.map(rule => (
                      <tr key={rule.key} className={rule.treatment}>
                        <td><code>{rule.rule}</code></td>
                        <td>{rule.treatmentText}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          ) : null}
          <p className="hint read-only">{label('ui.settings.readOnly')}</p>
        </section>

        <section id="outputs" className="card" aria-labelledby="outputs-title">
          <h3 id="outputs-title">{label('ui.settings.outputs')}</h3>
          <label className="option">
            <input type="checkbox" checked={outputs.github} disabled readOnly aria-describedby="output-github-hint" />
            {' '}<span>
              <span className="name">{label('ui.settings.outputs.github')}</span> <span id="output-github-hint" className="hint mono">{outputs.githubHint}</span>
            </span>
          </label>
          {' '}<label className="option">
            <input type="checkbox" checked={outputs.zip} disabled readOnly aria-describedby="output-zip-hint" />
            {' '}<span>
              <span className="name">{label('ui.settings.outputs.zip')}</span> <span id="output-zip-hint" className="hint">{label('ui.settings.outputs.zipHint')}</span>
            </span>
          </label>
          {' '}<label className={outputs.azure.className}>
            <input type="checkbox" checked={outputs.azure.checked} disabled readOnly aria-describedby="output-azure-hint" />
            {' '}<span>
              <span className="name">{label('ui.settings.outputs.azure')}</span> <span id="output-azure-hint" className="hint">{outputs.azure.hint}</span>
            </span>
          </label>
          {' '}<label className="field" htmlFor="output-target">{label('ui.settings.outputs.target')}</label>
          {' '}<input id="output-target" className="mono" type="text" readOnly value={outputs.target} placeholder={label('ui.settings.outputs.noRepository')} />
          <p className="hint small">{label('ui.settings.outputs.hint')}</p>
        </section>

        <section id="space-language" className="card wide" aria-labelledby="space-language-title">
          <h3 id="space-language-title">{label('ui.settings.language')}</h3>
          <p className="intro">{label('ui.settings.language.intro')}</p>
          <label className="field" htmlFor="space-language-choice">{label('ui.settings.language.field')}</label>
          {' '}<select id="space-language-choice" className="foundry-select narrow" value={language.value} disabled={language.disabled}
            onChange={event => language.setValue(event.target.value)}>
            {language.blankOption ? <option value="">—</option> : null}
            {language.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
          </select>
          {language.invalid ? <p className="refused" role="alert">{language.invalid}</p> : null}
          {language.refused ? <p className="refused" role="alert">{language.refused}</p> : null}
          <p className="hint small">{label('ui.settings.language.interface')}</p>
        </section>

        <section id="retention" className="card" aria-labelledby="retention-title">
          <h3 id="retention-title">{label('ui.settings.retention')}</h3>
          <span className="chip">{label('ui.settings.retention.default')}</span>
          {' '}<label className="field" htmlFor="retention-days">{label('ui.settings.retention.field')}</label>
          {' '}<span className="days narrow">
            <input id="retention-days" type="text" inputMode="numeric" value={retention.value} disabled={retention.disabled}
              onChange={event => retention.setValue(event.target.value)} aria-describedby="retention-unit retention-hint" />
            <span id="retention-unit">{label('ui.settings.retention.days')}</span>
          </span>
          {retention.invalid ? <p className="refused" role="alert">{retention.invalid}</p> : null}
          {retention.refused ? <p className="refused" role="alert">{retention.refused}</p> : null}
          <p id="retention-hint" className="hint small">{retention.hint}</p>
        </section>

        <section id="microcks" className="card" aria-labelledby="microcks-title">
          <div className="title-line">
            <h3 id="microcks-title">{label('ui.settings.microcks')}</h3>
            <span id="microcks-status" className={`status ${microcks.status}`} role="status">{microcks.statusText}</span>
          </div>
          <label className="field" htmlFor="microcks-url">{label('ui.settings.microcks.url')}</label>
          {' '}<input id="microcks-url" className="mono" type="text" readOnly value={microcks.url} placeholder={label('ui.settings.microcks.none')} />
          {' '}<label className="field" htmlFor="microcks-account">{label('ui.settings.microcks.account')}</label>
          {' '}<input id="microcks-account" className="mono" type="text" readOnly value={microcks.account} />
          {microcks.unreachable ? <p className="warning">{label('ui.settings.microcks.unreachableHint')}</p> : null}
          <p className="hint small">{label('ui.settings.microcks.hint')}</p>
        </section>
      </div>

      {change ? (
        <section className="change" aria-labelledby="settings-change-heading">
          <h3 id="settings-change-heading">{label('ui.context.preview')}</h3>
          <p className="intro">{label('ui.context.previewIntro')}</p>
          <div className="chips">
            {change.chips.target ? <span className="chip">{label('ui.context.target')} <code>{change.chips.target}</code></span> : null}
            <span className="chip">{label('ui.context.base')} <code>{change.chips.base}</code></span>
            {' '}<span className="chip">{label('ui.context.branch')} <code>{change.chips.branch}</code></span>
          </div>
          <div className="top">
            <section className="card" aria-labelledby="settings-files-heading">
              <h4 id="settings-files-heading">{label('ui.preview.files', 1)}</h4>
              <div className="file">
                <code>{change.file.path}</code>
                {' '}<span className="file-line">
                  <span className="file-status">{label('ui.preview.file.modified')}</span>
                  {' '}<span className="lines"><span className="added-count">{change.file.added}</span> <span className="removed-count">{change.file.removed}</span></span>
                </span>
              </div>
            </section>
            <section className="card" aria-labelledby="settings-diff-heading">
              <h4 id="settings-diff-heading"><code>{change.diff.path}</code></h4>
              <pre id="settings-diff">{change.diff.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}</pre>
            </section>
          </div>
          <section className="card pull-request" aria-labelledby="settings-pull-request-heading">
            <h4 id="settings-pull-request-heading">{label('ui.preview.pullRequest')}</h4>
            <label className="field" htmlFor="settings-change-title">{label('ui.preview.title')}</label>
            {' '}<input id="settings-change-title" type="text" readOnly value={change.pullRequest.title} />
            {' '}<label className="field" htmlFor="settings-body">{label('ui.preview.description')}</label>
            <textarea id="settings-body" rows={3} readOnly value={change.pullRequest.body} />
            {change.pullRequest.target ? (
              <div className="target">
                <div>
                  <label className="field" htmlFor="settings-target">{label('ui.context.target')}</label>
                  {' '}<select className="foundry-select" id="settings-target" value={change.pullRequest.target.value}
                    onChange={event => change.pullRequest.target?.choose(event.target.value)}>
                    {change.pullRequest.target.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
                  </select>
                </div>
                <div>
                  <label className="field" htmlFor="settings-base">{label('ui.context.base')}</label>
                  {' '}<input id="settings-base" type="text" value={change.pullRequest.target.base}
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
}
