import type { PreviewViewModel } from './usePreviewViewModel';

export type PreviewViewProps = { viewModel: PreviewViewModel };

// The Preview screen (PRD §19, Prévisualisation avant PR): markup only, everything it shows comes ready from the
// ViewModel.
export const PreviewView = ({ viewModel: vm }: PreviewViewProps) => {
  const { label, delivery, pullRequest, banner, target, description } = vm;
  return (
    <section id="preview" className="preview" aria-labelledby="preview-heading" aria-busy={vm.status === 'loading' ? 'true' : undefined}>
      <nav className="crumbs" aria-label={label('ui.preview.crumbs')}>
        <button type="button" className="link" onClick={vm.back}>{label('ui.tab.review')}</button> / {label('ui.preview.proposed')}
      </nav>
      <div className="zone-header">
        <div>
          <h2 id="preview-heading">{label('ui.preview')}</h2>
          <p>{label('ui.preview.intro')}</p>
        </div>
        <div className="actions">
          <button type="button" onClick={vm.back}>{label('ui.back')}</button>
          {delivery.kind === 'download' ? (
            <a className="button" href={delivery.href} data-download>{label('ui.download')}</a>
          ) : (
            <button type="button" disabled={delivery.disabled} onClick={delivery.approve}>{label('ui.approve')}</button>
          )}
          <button id="preview-pull-request" type="button" className="primary" disabled={pullRequest.disabled} onClick={pullRequest.open}>
            {pullRequest.text}
          </button>
        </div>
      </div>
      {vm.opened ? (
        <p id="pull-request-opened" className="opened" role="status">
          {label('ui.preview.opened')} <a href={vm.opened.address} target="_blank" rel="noopener">{vm.opened.address}</a>
        </p>
      ) : null}
      {vm.refused ? <p id="pull-request-refused" className="refused" role="alert">{vm.refused}</p> : null}
      {banner ? (
        <p id={banner.id} className={banner.className} role={banner.alert ? 'alert' : undefined}>{banner.text}</p>
      ) : null}
      {vm.status === 'ready' ? (
        <>
          <div className="chips">
            <span className="chip">{label('ui.preview.proposedBy')} <code>{vm.chips.proposedBy}</code></span>
            {' '}{vm.chips.noAi ? <span className="chip">{label('ui.preview.noAi')}</span> : null}
            <span className="chip decision">{label('ui.preview.decision')}</span>
          </div>
          {target ? (
            <div className="chips target">
              <label className="chip" htmlFor="pull-request-target">
                {label('ui.preview.target')}
                {' '}<select className="foundry-select" id="pull-request-target" value={target.value} onChange={event => target.choose(event.target.value)} disabled={target.disabled}>
                  {target.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
                </select>
              </label>
              {' '}<label className="chip" htmlFor="pull-request-base">
                {label('ui.preview.base')}
                {' '}<input id="pull-request-base" type="text" value={target.base} size={8} disabled={target.disabled}
                  onChange={event => target.setBase(event.target.value)} />
              </label>
              {' '}{target.branch ? <span className="chip branch">{label('ui.preview.branch')} <code>{target.branch}</code></span> : null}
            </div>
          ) : null}

          <div className="top">
            <section className="card files" aria-labelledby="preview-files-heading">
              <h3 id="preview-files-heading">{vm.files.heading}</h3>
              <ul id="preview-files" aria-labelledby="preview-files-heading">
                {vm.files.rows.map(row => (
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

            <section className="card diff" aria-labelledby="preview-diff-heading">
              <h3 id="preview-diff-heading"><code>{vm.diff.path}</code></h3>
              <pre id="preview-diff">{vm.diff.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}</pre>
              <h4>{vm.changes.heading}</h4>
              <ul id="preview-changes">
                {vm.changes.rows.map(row => (
                  <li key={row.key}>{row.text} <span className={`severity ${row.severity}`}>{row.severityText}</span></li>
                ))}
              </ul>
            </section>
          </div>

          <div className="bottom">
            <section className="card" aria-labelledby="preview-pull-request-heading">
              <h3 id="preview-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
              <label htmlFor="preview-title">{label('ui.preview.title')}</label>
              {' '}<input id="preview-title" type="text" value={description.title} onChange={event => description.setTitle(event.target.value)} />
              <label htmlFor="preview-body">{label('ui.preview.description')}</label>
              <textarea id="preview-body" rows={12} value={description.body} onChange={event => description.setBody(event.target.value)} />
              <button id="preview-save" type="button" disabled={description.disabled} onClick={description.save}>{label('ui.preview.save')}</button>
            </section>

            <section className="card" aria-labelledby="preview-checks-heading">
              <h3 id="preview-checks-heading">{label('ui.preview.checks')}</h3>
              <table id="preview-checks" aria-labelledby="preview-checks-heading">
                <thead>
                  <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
                </thead>
                <tbody>
                  {vm.checks.map(check => (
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
          </div>
        </>
      ) : null}
    </section>
  );
};
