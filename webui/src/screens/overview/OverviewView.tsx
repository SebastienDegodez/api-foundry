import { ContractTraffic } from './ContractTraffic';
import type { OverviewViewModel } from './useOverviewViewModel';

export type OverviewViewProps = { viewModel: OverviewViewModel };

// The overview (PRD §19, Vue d'ensemble): the same zones and ids as the Svelte front.
// Zone 6 is ContractCoverage.svelte (compact), zone 7 is overview/OperationCoverage.svelte and overview/Coverage.svelte.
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
          {' '}<span>{label('ui.overview.toReview')}</span>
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

      <div className="columns">
        <div className="main">
          <section className="zone panel contract-traffic" aria-labelledby="contract-traffic-title">
            <h3 id="contract-traffic-title">{label('ui.overview.contractVsTraffic')}</h3>
            {viewModel.contractTraffic ? (
              <ContractTraffic traffic={viewModel.contractTraffic} label={label} />
            ) : (
              <table>
                <thead>
                  <tr>
                    <th scope="col">{label('ui.overview.column.api')}</th>
                    <th scope="col">{label('ui.overview.column.operation')}</th>
                    <th scope="col">{label('ui.overview.column.finding')}</th>
                    <th scope="col">{label('ui.overview.column.impact')}</th>
                  </tr>
                </thead>
                <tbody>
                  <tr><td colSpan={4} className="empty">{label('ui.overview.contractVsTraffic.none')}</td></tr>
                </tbody>
              </table>
            )}
          </section>
          <section className="zone operations" aria-labelledby="operations-coverage-title">
            <header>
              <h3 id="operations-coverage-title">{label('ui.coverage.byOperation')}</h3>
              {viewModel.operationCoverage && (
                <p id="coverage-summary" className="summary">{viewModel.operationCoverage.summary}</p>
              )}
            </header>
            {viewModel.operationCoverage ? (
              <table>
                <thead>
                  <tr>
                    <th scope="col">{label('ui.coverage.operation')}</th>
                    <th scope="col">{label('ui.coverage.techniques')}</th>
                    <th scope="col">{label('ui.coverage.errorCase')}</th>
                  </tr>
                </thead>
                <tbody>
                  {viewModel.operationCoverage.rows.map(operation => (
                    <tr key={operation.operation}>
                      <td className="operation">{operation.operation}</td>
                      <td>
                        {operation.techniques.length > 0 ? (
                          operation.techniques.map(technique => (
                            <span key={technique} className="technique">{technique}</span>
                          ))
                        ) : (
                          <span className="none">{label('ui.coverage.noExample')}</span>
                        )}
                      </td>
                      <td>
                        {operation.errorCase ? (
                          <span className="covered">✓ {label('ui.coverage.withErrorCase')}</span>
                        ) : (
                          <span className="flag">{label('ui.coverage.noErrorCase')}</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            ) : (
              <p className="hint">{viewModel.noCoverage}</p>
            )}
          </section>
        </div>

        <div className="side">
          <section className="zone coverage" aria-labelledby="coverage-title">
            <h3 id="coverage-title">{label('ui.coverage.byTechnique')}</h3>
            {viewModel.techniqueCoverage ? (
              <>
                <ul className="bars">
                  {viewModel.techniqueCoverage.bars.map(bar => (
                    <li key={bar.code}>
                      <span className="technique-name">{bar.name}</span>
                      {' '}<span className="figure">{bar.figure}</span>
                      {' '}<span className="bar" aria-hidden="true"><span className="fill" style={{ width: bar.width }} /></span>
                    </li>
                  ))}
                  <li id="state-transitions">
                    <span className="technique-name">{viewModel.techniqueCoverage.transitions.name}</span>
                    {' '}<span className="figure">{viewModel.techniqueCoverage.transitions.figure}</span>
                    {' '}<span className="bar" aria-hidden="true">
                      <span className="fill" style={{ width: viewModel.techniqueCoverage.transitions.width }} />
                    </span>
                    {viewModel.techniqueCoverage.transitions.missing.map(missing => (
                      <span key={missing} className="missing">{missing}</span>
                    ))}
                  </li>
                  <li>
                    <span className="technique-name">{viewModel.techniqueCoverage.gherkin.name}</span>
                    {' '}<span className="figure">{viewModel.techniqueCoverage.gherkin.figure}</span>
                    {' '}<span className="bar" aria-hidden="true">
                      <span className="fill" style={{ width: viewModel.techniqueCoverage.gherkin.width }} />
                    </span>
                  </li>
                </ul>
                <p className="hint">{label('ui.coverage.artefacts')}</p>
              </>
            ) : (
              <p className="hint">{viewModel.noCoverage}</p>
            )}
          </section>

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
                    {' '}<span className="done">{pullRequest.status}</span>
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
                    {' '}<span className="done">✓ {label('ui.overview.deliveries.ready')}</span>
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
      </div>
    </section>
  );
};
