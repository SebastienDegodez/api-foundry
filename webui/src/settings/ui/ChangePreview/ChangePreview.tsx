import type { SettingsViewModel } from '../useSettingsViewModel';

type ChangePreviewProps = Pick<SettingsViewModel, 'label'> & { change: NonNullable<SettingsViewModel['change']> };

// The change « Save » previewed, and the pull request that proposes it.
export const ChangePreview = ({ label, change }: ChangePreviewProps) => (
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
);
