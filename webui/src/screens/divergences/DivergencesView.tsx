import { Fragment, type ReactNode } from 'react';
import type { DivergencesViewModel } from './useDivergencesViewModel';

export type DivergencesViewProps = {
  viewModel: DivergencesViewModel;
  // The preview of the update of a contract, which replaces the zones under the header.
  correction: ReactNode;
  // The coverage of each contract by its traffic (zone 3), with its own ViewModel.
  coverage: ReactNode;
  // « Who is right? » (zone 5 of the detail), with its own ViewModel.
  followUp: ReactNode;
};

// The Contract vs traffic screen (PRD §19): markup only, everything it shows comes ready from the ViewModel.
export const DivergencesView = ({ viewModel: vm, correction, coverage, followUp }: DivergencesViewProps) => {
  const { label, detail, divergences, secondaries, unmatched } = vm;
  return (
    <section id="divergences" className="divergences" aria-label={label('ui.tab.divergences')}>
      <header className="zone heading">
        <h2>{label('ui.divergences.title')}</h2>
        <p>{label('ui.divergences.intro')}</p>
      </header>

      {vm.correcting ? (
        correction
      ) : detail ? (
        <section id="divergence-detail" className="zone card" aria-labelledby="divergence-detail-title">
          <button type="button" className="link back" disabled={detail.back.disabled} onClick={detail.back.run}>{detail.back.text}</button>
          <div className="heading detail-heading">
            <h3 id="divergence-detail-title" tabIndex={-1} ref={detail.titleNode}>
              <span className="api">{detail.api}</span> <code className="operation">{detail.operation}</code>
            </h3>
            <span className={detail.impact.className}>{detail.impact.text}</span>
          </div>
          <p className="chips">
            {detail.chips.map(chip => <span key={chip.key} className="chip">{chip.text}</span>)}
          </p>

          <h4>{label('ui.divergence.differences')}</h4>
          <p className="intro">{label('ui.divergence.differences.intro')}</p>
          <div className="scroll">
            <table id="field-differences">
              <thead>
                <tr>
                  <th scope="col">{label('ui.divergence.field')}</th>
                  <th scope="col">{label('ui.divergence.contract')}</th>
                  <th scope="col">{label('ui.divergence.traffic')}</th>
                  <th scope="col">{label('ui.divergences.impact')}</th>
                  <th scope="col">{label('ui.divergences.level')}</th>
                  <th scope="col">{label('ui.divergence.rule')}</th>
                  <th scope="col">{label('ui.followUp.column')}</th>
                </tr>
              </thead>
              <tbody>
                {detail.differences.map(difference => (
                  <tr key={difference.key} className={difference.className}>
                    <td><code className="field">{difference.place}</code></td>
                    <td className="declared">{difference.declared}</td>
                    <td className="observed">{difference.observed}</td>
                    <td className={difference.impact.className}>{difference.impact.text}</td>
                    <td className={difference.level.className}>{difference.level.text}</td>
                    <td><code className="rule">{difference.rule}</code></td>
                    <td className="follow-up">{difference.followUp}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="columns">
            <section id="declared-contract" aria-labelledby="declared-contract-title">
              <h4 id="declared-contract-title">{label('ui.divergence.declaredContract')}</h4>
              <p className="intro">{label('ui.divergence.declaredContract.intro')}</p>
              <dl>
                {detail.declared.map(declared => (
                  <Fragment key={declared.key}>
                    <dt><code>{declared.place}</code></dt>
                    <dd>{declared.text}</dd>
                  </Fragment>
                ))}
              </dl>
            </section>
            <section id="observed-traffic" aria-labelledby="observed-traffic-title">
              <h4 id="observed-traffic-title">{label('ui.divergence.observedTraffic')}</h4>
              <p className="intro">{label('ui.divergence.observedTraffic.intro')}</p>
              <ul>
                {detail.observed.map(observed => (
                  <li key={observed.key} data-field={observed.field}>
                    <code>{observed.place}</code>
                    {' '}<span className="observed">{observed.text}</span>
                    {' '}<span className="traces">
                      {observed.traces.map(trace => <code key={trace.key} className="trace" title={trace.trace}>{trace.text}</code>)}
                      {' '}{observed.none ? <span className="muted">{observed.none}</span> : null}
                      {' '}{observed.more ? <span className="muted">{observed.more}</span> : null}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          </div>

          {followUp}
        </section>
      ) : (
        <>
          <section id="field-divergences" className="zone card" aria-labelledby="field-divergences-title">
            <h3 id="field-divergences-title">{label('ui.divergences.fields')}</h3>
            <p className="intro">{divergences.intro}</p>
            <div id="divergence-filters" className="filters" role="group" aria-label={label('ui.divergences.filters')}>
              {divergences.filters.map(filter => (
                <button key={filter.choice} type="button" className="filter" aria-pressed={filter.pressed} onClick={filter.select}>
                  {filter.text} <span className="count">{filter.count}</span>
                </button>
              ))}
            </div>
            {divergences.rows.length > 0 ? (
              <div className="scroll">
                <table id="divergence-list">
                  <thead>
                    <tr>
                      <th scope="col">{label('ui.divergences.api')}</th>
                      <th scope="col">{label('ui.divergences.operation')}</th>
                      <th scope="col">{label('ui.divergences.finding')}</th>
                      <th scope="col">{label('ui.divergences.impact')}</th>
                      <th scope="col">{label('ui.divergences.level')}</th>
                      <th scope="col">{label('ui.followUp.column')}</th>
                      <th scope="col"><span className="hidden">{label('ui.divergences.review')}</span></th>
                    </tr>
                  </thead>
                  <tbody>
                    {divergences.rows.map(row => (
                      <tr key={row.key} className={row.className}>
                        <td className="api">{row.api}</td>
                        <td>
                          <code className="operation">{row.operation}</code>
                          {' '}{row.unread ? <span className="unread">{row.unread}</span> : null}
                        </td>
                        <td className="finding">{row.finding}</td>
                        <td className={row.impact.className}>{row.impact.text}</td>
                        <td className={row.level.className}>{row.level.text}</td>
                        <td className="follow-up">{row.followUp}</td>
                        <td className="actions">
                          <button type="button" className="link" aria-label={row.review.ariaLabel} onClick={row.review.run}>{row.review.text}</button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ) : divergences.none ? (
              <p className="muted">{label('ui.divergences.none')}</p>
            ) : null}
            {divergences.unreached.map(source => <p key={source.key} className="muted unreached">{source.text}</p>)}
          </section>

          <section id="contract-coverage" className="zone card" aria-labelledby="contract-coverage-title">
            <h3 id="contract-coverage-title">{label('ui.coverage.traffic.title')}</h3>
            {vm.coverage.intro ? <p className="intro">{vm.coverage.intro}</p> : null}
            <div className="scroll">{coverage}</div>
          </section>

          <section id="secondary-sources" className="zone card" aria-labelledby="secondary-sources-title">
            <h3 id="secondary-sources-title">{label('ui.divergences.secondary')}</h3>
            <p className="intro">{label('ui.divergences.secondary.intro')}</p>
            <ul className="secondaries">
              {secondaries.rows.map(source => (
                <li key={source.key} data-api={source.key}>
                  <span className="api">{source.api}</span>
                  {' '}<span className="chip">{source.secondary}</span>
                  {' '}<span className="against">{source.against}</span>
                  {' '}<span className={`comparison ${source.comparison.kind}`}>{source.comparison.text}</span>
                </li>
              ))}
              {secondaries.none ? <li className="muted">{label('ui.divergences.secondary.none')}</li> : null}
            </ul>
          </section>

          <section id="unmatched-traffic" className="zone card" aria-labelledby="unmatched-traffic-title">
            <h3 id="unmatched-traffic-title">{label('ui.divergences.unmatched')}</h3>
            <p className="intro">{label('ui.divergences.unmatched.intro')}</p>
            {unmatched.flows.length > 0 ? (
              <>
                <div className="scroll">
                  <table>
                    <thead>
                      <tr>
                        <th scope="col">{label('ui.divergences.service')}</th>
                        <th scope="col">{label('ui.divergences.host')}</th>
                        <th scope="col" className="number">{label('ui.divergences.exchanges')}</th>
                        <th scope="col"><span className="hidden">{label('ui.divergences.addMapping')}</span></th>
                      </tr>
                    </thead>
                    <tbody>
                      {unmatched.flows.map(flow => (
                        <Fragment key={flow.key}>
                          <tr className="flow" data-service={flow.service}>
                            <td>
                              <code className="service">{flow.service}</code>
                              {' '}{flow.unknownApi ? <span className="unknown-api">{flow.unknownApi}</span> : null}
                            </td>
                            <td><code className="host">{flow.host}</code></td>
                            <td className="number">{flow.exchanges}</td>
                            <td className="actions">
                              <button type="button" className="link" aria-expanded={flow.mapping.expanded} aria-label={flow.mapping.ariaLabel}
                                disabled={flow.mapping.disabled} onClick={flow.mapping.toggle}>{flow.mapping.text}</button>
                            </td>
                          </tr>
                          {flow.panel ? (
                            <tr className="mapping">
                              <td colSpan={4}>
                                <label htmlFor="mapping-api">{flow.panel.label}</label>
                                {' '}<select className="foundry-select" id="mapping-api" value={flow.panel.value} onChange={event => flow.panel?.choose(Number(event.target.value))}>
                                  {flow.panel.options.map((option, index) => <option key={option.key} value={index}>{option.text}</option>)}
                                </select>
                                <pre id="mapping-snippet" tabIndex={-1} ref={flow.panel.snippetNode}><code>{flow.panel.snippet}</code></pre>
                                <p className="hint">{flow.panel.hint}</p>
                              </td>
                            </tr>
                          ) : null}
                        </Fragment>
                      ))}
                    </tbody>
                  </table>
                </div>
                {unmatched.unlisted ? <p id="unmatched-unlisted" className="muted">{unmatched.unlisted}</p> : null}
              </>
            ) : unmatched.none ? (
              <p className="muted">{label('ui.divergences.unmatched.none')}</p>
            ) : null}
          </section>
        </>
      )}
    </section>
  );
};
