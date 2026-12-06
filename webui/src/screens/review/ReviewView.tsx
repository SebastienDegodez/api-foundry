import type { ItemRow, ReviewViewModel } from './useReviewViewModel';

export type ReviewViewProps = { viewModel: ReviewViewModel };

// The editor and the rejection form of an example, under its row.
const Panels = ({ row, label }: { row: ItemRow; label: ReviewViewModel['label'] }) => (
  <>
    {row.editor ? (
      <form className="panel" aria-label={row.editor.heading} onSubmit={event => { event.preventDefault(); row.editor?.save(); }}>
        {row.editor.fields.map(field => (
          <div key={field.path} className={`field${field.refused ? ' refused' : ''}`}>
            <label htmlFor={field.id}><code>{field.path}</code></label>
            {' '}<input id={field.id} type="text" value={field.value} onChange={event => field.change(event.target.value)}
              aria-invalid={field.invalid ? 'true' : 'false'} aria-describedby={field.describedBy} />
            {field.conformance ? (
              <p id={field.conformance.id} className={`conformance ${field.conformance.tone}`} role="status">
                {field.conformance.text}
              </p>
            ) : null}
          </div>
        ))}
        {row.editor.nothing ? <p className="hint">{label('ui.correct.nothing')}</p> : null}
        <div className="actions">
          <button type="button" className="primary" disabled={row.editor.blocked} onClick={row.editor.acceptCorrected}>
            {label('ui.accept')}
          </button>
          {' '}<button type="submit" disabled={row.editor.blocked}>{label('ui.correct.save')}</button>
          {' '}<button type="button" onClick={row.editor.cancel}>{label('ui.cancel')}</button>
        </div>
      </form>
    ) : null}
    {row.rejecter ? (
      <form className="panel" aria-label={row.rejecter.heading} onSubmit={event => { event.preventDefault(); row.rejecter?.submit(); }}>
        <label className="field">
          <span>{label('ui.reject.reason')}</span>
          {' '}<input type="text" value={row.rejecter.reason} onChange={event => row.rejecter?.setReason(event.target.value)} />
        </label>
        <div className="actions">
          <button type="submit" className="danger" disabled={row.rejecter.disabled}>{label('ui.reject.confirm')}</button>
          {' '}<button type="button" onClick={row.rejecter.cancel}>{label('ui.cancel')}</button>
        </div>
      </form>
    ) : null}
  </>
);

// The Review screen (PRD §19, Revue des exemples): markup only, everything it shows comes ready from the ViewModel.
export const ReviewView = ({ viewModel: vm }: ReviewViewProps) => {
  const { label, header, why, delivery } = vm;
  if (!vm.loaded) {
    return <section className="review" aria-labelledby="review-heading" aria-busy="true"><h2 id="review-heading" className="visually-hidden">{label('ui.review.heading')}</h2></section>;
  }
  return (
    <section className="review" aria-labelledby="review-heading">
      <header className="zone-header">
        <span className="protocol">REST</span>
        {' '}<span className="api">{header.apiName} {header.apiVersion}</span>
        <h2 id="review-heading">{label('ui.review.heading')}</h2>
        <span className="proposal-id">{label('ui.review.proposal')} <code>{header.proposalId}</code></span>
        {' '}<span className="seed">
          {label('ui.review.seed')} <code>foundry.seed = {header.seed}</code>
          {' · '}
          <span id="auto-accept" className={`auto-accept ${header.autoAccept.tone}`}>{header.autoAccept.text}</span>
          {' · '}
          <span id="auto-merge" className={`auto-merge ${header.autoMerge.tone}`}>{header.autoMerge.text}</span>
        </span>
        {header.regenerate ? (
          <button id="review-regenerate-ai" type="button" className="regenerate-ai" disabled={header.regenerate.disabled}
            title={label('ui.generate.regenerateAi.hint')} onClick={header.regenerate.run}>
            {label('ui.generate.regenerateAi')}
          </button>
        ) : null}
      </header>

      {vm.mergeLine ? (
        <p id="automatic-merge" className={`automatic-merge ${vm.mergeLine.tone}`} role="status">
          {vm.mergeLine.text}{' '}
          {vm.mergeLine.address ? (
            <a href={vm.mergeLine.address} target="_blank" rel="noopener noreferrer">{label('ui.review.autoMerge.pullRequest')}</a>
          ) : null}
        </p>
      ) : null}

      {vm.withdrawal ? (
        <p id="withdrawal" className="withdrawal" role="status">
          {label('ui.decision.withdrawalProposed')}{' '}
          {' '}<button type="button" onClick={vm.withdrawal.open}>{label('ui.decision.withdrawalOpen')}</button>
        </p>
      ) : null}

      <div className="filters" role="group" aria-label={label('ui.review.filters')}>
        {vm.filters.map(filter => (
          <button key={filter.key} type="button" className="filter" aria-pressed={filter.pressed} onClick={filter.choose}>
            {filter.text} <span className="filter-count">{filter.count}</span>
          </button>
        ))}
      </div>

      <div className="columns">
        <div className="main">
          <section className="card examples" aria-labelledby="examples-heading">
            <h3 id="examples-heading" className="visually-hidden">{label('ui.examples')}</h3>
            {vm.thresholdInvalid ? <p className="threshold-invalid" role="alert">⚠ {vm.thresholdInvalid}</p> : null}
            <div className="row heading" aria-hidden="true">
              <span>{label('ui.review.column.example')}</span>
              {' '}<span>{label('ui.review.column.technique')}</span>
              {' '}<span>{label('ui.review.column.origins')}</span>
              {' '}<span>{label('ui.review.column.trace')}</span>
              {' '}<span>{label('ui.review.column.score')}</span>
              {' '}<span>{label('ui.review.column.decision')}</span>
            </div>
            <ul id="items" aria-labelledby="examples-heading">
              {vm.rows.map(row => (
                <li key={row.key} id={row.key} className={`row item ${row.decision}${row.selected ? ' selected' : ''}${row.ai ? ' ai' : ''}`}>
                  <div className="example">
                    <span className="number">#{row.number}</span>
                    {' '}<code className="operation">{row.operation}</code>
                    {' '}<button type="button" className="item-name" aria-pressed={row.selected} onClick={row.select}>{row.itemName}</button>
                    {' '}{row.ai ? <span className="ai-generated">{label('ui.review.aiGenerated')}</span> : null}
                    {' '}{row.outside ? <span className="outside">⚠ {row.outside}</span> : null}
                  </div>
                  <div className="technique-cell">
                    <span className="technique">{row.technique}</span>
                    {' '}{row.subtitle ? <span className="class-subtitle">{row.subtitle}</span> : null}
                    {' '}{row.algorithm ? <code className="algorithm">{row.algorithm}</code> : null}
                  </div>
                  <div className="origins">
                    {row.origins.map(origin => <span key={origin.kind} className={`origin origin-${origin.kind}`}>{origin.text}</span>)}
                  </div>
                  <div className="trace">
                    {row.trace.kind === 'scenario' ? <code>{row.trace.text}</code>
                      : row.trace.kind === 'calls' ? <span className="calls">{row.trace.text}</span>
                      : <span aria-hidden="true">{row.trace.text}</span>}
                  </div>
                  <div className={`score${row.score.below ? ' below' : ''}`}>
                    {row.score.value ? (
                      <>
                        <span className="score-value">{row.score.value}</span>
                        {' '}{row.score.below ? <span className="below-threshold">{row.score.belowText}</span> : null}
                      </>
                    ) : <span aria-hidden="true">—</span>}
                  </div>
                  <div className="decision">
                    {row.corrected ? <span className="corrected">{label('ui.decision.corrected')}</span> : null}
                    {row.pending && !row.editor ? (
                      <div className="actions">
                        <button type="button" className="primary" onClick={row.accept}>{label('ui.accept')}</button>
                        {' '}<button type="button" onClick={row.edit}>{label('ui.edit')}</button>
                        {' '}<button type="button" onClick={row.startRejecting}>{label('ui.reject')}</button>
                      </div>
                    ) : null}
                    {row.decided ? (
                      <>
                        <p className={`verdict ${row.decision}`}>{row.decided.text}</p>
                        {row.decided.cancellable ? (
                          <button type="button" className="cancel-acceptance" title={label('ui.decision.cancelAcceptance.title')}
                            onClick={row.cancelAcceptance}>
                            {label('ui.decision.cancelAcceptance')}
                          </button>
                        ) : null}
                        {row.decided.reason ? <p className="reason">{row.decided.reason}</p> : null}
                      </>
                    ) : null}
                  </div>
                  <Panels row={row} label={label} />
                </li>
              ))}
            </ul>
          </section>

          {vm.proposalNotes.length > 0 ? (
            <ul id="proposal-notes" className="card notes">
              {vm.proposalNotes.map((note, index) => <li key={index} className="note">{note}</li>)}
            </ul>
          ) : null}
          {vm.notices.length > 0 ? (
            <section className="card">
              <h3 id="notices-heading">{label('ui.notices')}</h3>
              <ul id="notices" aria-labelledby="notices-heading">
                {vm.notices.map((notice, index) => <li key={index}>{notice}</li>)}
              </ul>
            </section>
          ) : null}
          <section className="card">
            <details className="uncovered">
              <summary><h3 id="uncovered-heading">{vm.uncovered.heading}</h3></summary>
              <ul id="uncovered" aria-labelledby="uncovered-heading">
                {vm.uncovered.lines.map((line, index) => <li key={index}>{line}</li>)}
              </ul>
            </details>
          </section>
        </div>

        <aside className="side">
          <section className="card" aria-labelledby="example-preview-heading">
            <h3 id="example-preview-heading">{vm.preview.heading}</h3>
            {vm.preview.example ? (
              <>
                <pre className="example-summary">
                  <span className="call">{vm.preview.example.call}</span>
                  {vm.preview.example.requestBody ? <>{'\n'}{vm.preview.example.requestBody}</> : null}
                  {vm.preview.example.answer ? <>{'\n'}<span className="answer">{vm.preview.example.answer}</span></> : null}
                  {vm.preview.example.responseBody ? <>{'\n'}{vm.preview.example.responseBody}</> : null}
                </pre>
                <details className="full">
                  <summary>{label('ui.review.preview.full')}</summary>
                  <pre className="example-full">{vm.preview.example.full}</pre>
                </details>
              </>
            ) : <p className="hint">{label('ui.review.preview.none')}</p>}
          </section>
          <section className="card why" aria-labelledby="why-heading">
            <h3 id="why-heading">{label('ui.review.why')}</h3>
            {why ? (
              <>
                <ul className="short">
                  {why.reasons.map(reason => (
                    <li key={reason.key} className={reason.tone || undefined}>
                      {reason.code ? <><code>{reason.code}</code>{': '}</> : null}{reason.text}
                    </li>
                  ))}
                </ul>
                <section className={`confidence${why.confidence.below ? ' below' : ''}`} aria-labelledby="confidence-heading">
                  <h4 id="confidence-heading">
                    {why.confidence.heading}
                    {' '}{why.confidence.belowHeading ? <span className="below-threshold">{why.confidence.belowHeading}</span> : null}
                  </h4>
                  {!why.confidence.none ? (
                    <table className="shares">
                      <caption className="visually-hidden">{label('ui.review.score.caption')}</caption>
                      <tbody>
                        {why.confidence.shares.map(share => (
                          <tr key={share.kind} className={`share share-${share.kind}`}>
                            <th scope="row"><span className={`origin origin-${share.kind}`}>{share.origin}</span></th>
                            <td>{share.text}</td>
                            <td className="contribution">{share.contribution}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  ) : null}
                  <p className="weights">{why.confidence.weights}</p>
                </section>
                <details className="all-values">
                  <summary>{why.allValues.summary}</summary>
                  <ul className="values">
                    {why.allValues.values.map(value => <li key={value.path}>{value.text}</li>)}
                  </ul>
                </details>
              </>
            ) : null}
            <h4>{label('ui.review.sources')}</h4>
            <ol className="sources">
              {vm.sources.map(source => <li key={source}>{source}</li>)}
            </ol>
          </section>
        </aside>
      </div>

      <footer className="card delivery">
        <p id="pending" role="status">
          <strong>{delivery.accepted}</strong>
          {' · '}{delivery.rejected}{' · '}{delivery.pending}
          {delivery.withdrawn ? <>{' · '}{delivery.withdrawn}</> : null}
        </p>
        <div className="actions">
          <button id="preview-open" type="button" onClick={delivery.openPreview}>{label('ui.preview.open')}</button>
          {delivery.approved ? (
            <a id="download" className="button" href={delivery.download} data-download>{label('ui.download')}</a>
          ) : (
            <button id="approve" type="button" onClick={delivery.approve}>{label('ui.approve')}</button>
          )}
          <button id="pull-request-open" type="button" className="primary" disabled={delivery.pullRequest.disabled}
            aria-describedby={delivery.pullRequest.describedBy} onClick={delivery.pullRequest.open}>
            {delivery.pullRequest.text}
          </button>
        </div>
        {delivery.unavailable ? (
          <p id="pull-request-unavailable" className={delivery.unavailable.className} role={delivery.unavailable.alert ? 'alert' : undefined}>
            {delivery.unavailable.text}
          </p>
        ) : null}
      </footer>
    </section>
  );
};
