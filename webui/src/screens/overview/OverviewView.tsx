import type { OverviewViewModel } from './useOverviewViewModel';

export type OverviewViewProps = { viewModel: OverviewViewModel };

// The overview (PRD §19, Vue d'ensemble): the same zones and ids as the Svelte front.
// TODO(zones 6 and 7): "Contract vs traffic" with the coverage by operation, and the coverage by technique, as in
// ContractCoverage.svelte, overview/Coverage.svelte and overview/OperationCoverage.svelte.
export const OverviewView = ({ viewModel }: OverviewViewProps) => {
  const { label } = viewModel;
  return (
    <section className="overview" aria-label={label('ui.tab.overview')}>
      <section className="zone waiting" aria-labelledby="waiting-title">
        <div className="waiting-text">
          <h2 id="waiting-title">{label('ui.overview.waiting')}</h2>
          <p>{label('ui.overview.waiting.intro')}</p>
        </div>
        <p className="tile">
          <strong id="pending-count">{viewModel.pending}</strong>
          <span>{label('ui.overview.toReview')}</span>
        </p>
      </section>

      <div className="cards">
        <section className="zone card" aria-labelledby="traffic-title">
          <h3 id="traffic-title" className="eyebrow">{label('ui.overview.traffic')}</h3>
          <p className="status"><span className="dot" aria-hidden="true" />{label('ui.overview.traffic.off')}</p>
          <p className="hint">{label('ui.overview.traffic.hint')}</p>
        </section>
        <section className="zone card" aria-labelledby="contracts-title">
          <h3 id="contracts-title" className="eyebrow">{label('ui.overview.contracts')}</h3>
          <p id="contracts-count" className="figure">{viewModel.contractsFigure}</p>
          <p className="hint">{viewModel.contractsHint}</p>
        </section>
        <section className="zone card" aria-labelledby="divergences-title">
          <h3 id="divergences-title" className="eyebrow">{label('ui.overview.divergences')}</h3>
          <p className="figure">—</p>
          <p className="hint">{label('ui.overview.divergences.none')}</p>
        </section>
        <section className="zone card" aria-labelledby="built-title">
          <h3 id="built-title" className="eyebrow">{label('ui.overview.builtBy')}</h3>
          <p id="built-by-figure" className="figure">{viewModel.builtByFigure}</p>
          <p className="hint">{viewModel.builtByHint}</p>
        </section>
      </div>

      <div className="side">
        <section className="zone panel" aria-labelledby="deliveries-title">
          <h3 id="deliveries-title">{label('ui.overview.deliveries')}</h3>
          {viewModel.pullRequests.length > 0 && (
            <ul id="delivered-pull-requests" className="rows">
              {viewModel.pullRequests.map(pullRequest => (
                <li key={pullRequest.address}>
                  <span>
                    <span className="muted">{pullRequest.forge}</span>{' '}
                    <a className="mono" href={pullRequest.address} target="_blank" rel="noopener">#{pullRequest.number}</a>{' '}
                    <span className="muted">
                      {pullRequest.kind}
                      {pullRequest.file && <> <code>{pullRequest.file}</code></>}
                    </span>
                  </span>
                  <span className="done">{pullRequest.status}</span>
                </li>
              ))}
            </ul>
          )}
          {viewModel.archives.length > 0 && (
            <ul className="rows">
              {viewModel.archives.map(archive => (
                <li key={archive.name}>
                  <span>
                    <span className="muted">{label('ui.overview.deliveries.zip')}</span>{' '}
                    <a className="mono" href={archive.href} data-download="">{archive.name}</a>
                  </span>
                  <span className="done">✓ {label('ui.overview.deliveries.ready')}</span>
                </li>
              ))}
            </ul>
          )}
          {viewModel.noDelivery && <p className="empty">{label('ui.overview.deliveries.none')}</p>}
        </section>

        <section id="decision-log" className="zone panel" aria-labelledby="log-title">
          <h3 id="log-title">{label('ui.overview.log')}</h3>
          {viewModel.log.length > 0 ? (
            <ul className="log">
              {viewModel.log.map(row => (
                <li key={row.key}>
                  <strong>{row.who}</strong> {row.what} <span className="muted">· {row.when}</span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="empty">{label('ui.overview.log.none')}</p>
          )}
          <p id="team-rule" className="team-rule">
            <strong>{viewModel.teamRule.title}</strong> {viewModel.teamRule.summary}{' '}
            <span className="muted">· {viewModel.teamRule.state}</span>
          </p>
          <p id="merge-rule" className="team-rule">
            <strong>{viewModel.mergeRule.title}</strong> {viewModel.mergeRule.summary}{' '}
            <span className="muted">· {viewModel.mergeRule.state}</span>
          </p>
        </section>
      </div>
    </section>
  );
};
