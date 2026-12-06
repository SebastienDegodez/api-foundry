import { Fragment } from 'react';
import type { AuditCorrectionViewModel } from './useAuditCorrectionViewModel';

export type AuditCorrectionViewProps = { viewModel: AuditCorrectionViewModel };

// The preview of a contract correction before its pull request (PRD §19, Prévisualisation avant PR): markup only,
// everything it shows comes ready from the ViewModel.
export const AuditCorrectionView = ({ viewModel: vm }: AuditCorrectionViewProps) => {
  const { label, pullRequest, chips, alert, file, compatibility } = vm;
  return (
    <section id="correction" className="correction" aria-labelledby="correction-heading">
      <nav className="crumbs" aria-label={label('ui.preview.crumbs')}>
        <button type="button" className="link" disabled={vm.leaving.disabled} onClick={vm.back}>{vm.crumb}</button> / {label('ui.preview.proposed')}
      </nav>
      <div className="zone-header">
        <div>
          <h2 id="correction-heading">{label('ui.correction.heading')}</h2>
          <p>{label('ui.correction.headingIntro')}</p>
        </div>
        <div className="actions">
          <button type="button" disabled={vm.leaving.disabled} onClick={vm.back}>{label('ui.back')}</button>
          {' '}<button type="button" onClick={vm.download}>{label('ui.correction.download')}</button>
          {pullRequest ? (
            <button type="button" className="primary" disabled={pullRequest.disabled} onClick={pullRequest.open}>{pullRequest.text}</button>
          ) : null}
        </div>
      </div>
      {vm.opened ? (
        <p className="opened" role="status">{label('ui.correction.opened')} <a href={vm.opened.address}>{vm.opened.address}</a></p>
      ) : null}
      {vm.refused ? <p className="refused" role="alert">{vm.refused}</p> : null}

      <div className="chips">
        <span className="chip">{label('ui.preview.proposedBy')} <code>{chips.proposedBy}</code></span>
        {' '}<span className="chip">{label('ui.preview.noAi')}</span>
        {' '}<span className="chip decision">{label('ui.preview.decision')}</span>
      </div>
      <div className="chips">
        {chips.target ? (
          <>
            <span className="chip">{label('ui.correction.target')} <code>{chips.target.repository}</code></span>
            {' '}<span className="chip">{label('ui.correction.base')} <code>{chips.target.base}</code></span>
            {' '}{chips.target.branch ? <span className="chip">{label('ui.correction.branch')} <code>{chips.target.branch}</code></span> : null}
          </>
        ) : (
          <span className="chip">{label('ui.correction.source')} <code>Microcks</code></span>
        )}
      </div>
      {alert ? (
        <p id="compatibility-alert" className={alert.className} role={alert.role}><strong>{alert.strong}</strong> {alert.text}</p>
      ) : null}
      {vm.notDeliverable ? <p id="correction-not-deliverable" className="banner" role="status">{vm.notDeliverable}</p> : null}

      <div className="top">
        <section className="card files" aria-labelledby="correction-files-heading">
          <h3 id="correction-files-heading">{label('ui.preview.files', 1)}</h3>
          <div className="file">
            <code>{file.path}</code>
            {' '}<span className="file-line">
              <span className="status">{label('ui.preview.file.modified')}</span>
              {' '}<span className="lines"><span className="added-count">{file.added}</span> <span className="removed-count">{file.removed}</span></span>
            </span>
            {' '}<span id="file-compatibility" className={`verdict ${file.verdict}`}>{file.verdictText}</span>
            {file.differencesLink ? (
              <button type="button" className="link small" disabled={vm.leaving.disabled} onClick={vm.showDifferences}>{label('ui.correction.differencesLink')}</button>
            ) : null}
          </div>
        </section>

        <section className="card diff" aria-labelledby="correction-diff-heading">
          <h3 id="correction-diff-heading"><code>{vm.diff.path}</code></h3>
          <pre id="correction-diff">
            {vm.diff.hunks.map(hunk => (
              <Fragment key={hunk.key}>
                <div className="hunk">{hunk.header}</div>
                {hunk.lines.map(line => <div key={line.key} className={line.kind}>{line.text}</div>)}
              </Fragment>
            ))}
          </pre>
          <h4>{label('ui.preview.why')}</h4>
          <ul id="correction-reasons">
            {vm.reasons.map(why => (
              <li key={why.key} className={why.left ? 'left' : undefined}>
                <span className="message">{why.message}</span> <span className="where">{why.where}</span>{' '}
                <span className="outcome">{why.outcome}</span>
              </li>
            ))}
          </ul>
          <h4 id="compatibility-heading">{label('ui.compatibility.title')} · <code>{compatibility.algorithm}</code></h4>
          <p id="compatibility-verdict" className={`verdict ${compatibility.verdict}`}>
            {compatibility.text}
            {file.differencesLink ? (
              <button id="differences-link" type="button" className="link" disabled={vm.leaving.disabled} onClick={vm.showDifferences}>{label('ui.correction.differencesLink')}</button>
            ) : null}
          </p>
          {compatibility.changes.length ? (
            <ul id="compatibility-changes">
              {compatibility.changes.map(change => (
                <li key={change.key} className={change.verdict}>
                  <span className="message">{change.message}</span> <span className="where">{change.where}</span>{' '}
                  <span className="change-verdict">{change.outcome}</span>
                </li>
              ))}
            </ul>
          ) : null}
          {compatibility.none ? <p id="compatibility-none" className="where">{label('ui.compatibility.none')}</p> : null}
        </section>
      </div>

      <div className={`bottom${vm.deliverable ? '' : ' alone'}`}>
        <section className="card pull-request" aria-labelledby="correction-pull-request-heading">
          <h3 id="correction-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
          <label htmlFor="correction-title">{label('ui.preview.title')}</label>
          {' '}<input id="correction-title" type="text" readOnly value={vm.text.title} />
          {' '}<label htmlFor="correction-body">{label('ui.preview.description')}</label>
          <textarea id="correction-body" rows={12} readOnly value={vm.text.body} />
        </section>

        {vm.deliverable ? (
          <section className="card checks" aria-labelledby="correction-checks-heading">
            <h3 id="correction-checks-heading">{label('ui.correction.checks')}</h3>
            <table id="correction-checks" aria-labelledby="correction-checks-heading">
              <thead>
                <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
              </thead>
              <tbody>
                {vm.checks.map(check => (
                  <tr key={check.check} className={check.outcome}>
                    <td>
                      {check.name}
                      {check.findings.map((finding, index) => <p key={index} className="finding">{finding}</p>)}
                    </td>
                    <td className="outcome">{check.outcomeText}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <p className="hint">{label('ui.correction.checks.hint')}</p>
          </section>
        ) : null}
      </div>
    </section>
  );
};
