import type { ContextViewModel } from '../useContextViewModel';

export type ChangePreviewProps = {
  label: ContextViewModel['label'];
  change: NonNullable<ContextViewModel['change']>;
};

// The pull request a change would open: its file, its diff, its title and description, and where it is opened.
export const ChangePreview = ({ label, change }: ChangePreviewProps) => (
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
);
