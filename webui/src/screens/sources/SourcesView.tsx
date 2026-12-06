import type { ReactNode } from 'react';
import type { SourcesViewModel } from './useSourcesViewModel';

export type SourcesViewProps = {
  viewModel: SourcesViewModel;
  // The contracts and the path patterns (zone 2), each with its own ViewModel, between the heading and the columns.
  contracts: ReactNode;
  patterns: ReactNode;
};

// The Sources screen (PRD §19, Sources): markup only, everything it shows comes ready from the ViewModel.
export const SourcesView = ({ viewModel: vm, contracts, patterns }: SourcesViewProps) => {
  const { label, listener, har, candidates, repositories } = vm;
  return (
    <section id="sources" className="sources" aria-label={label('ui.tab.sources')}>
      <header className="zone heading">
        <h2>{label('ui.sources.title')}</h2>
        <p>{label('ui.sources.intro')}</p>
      </header>

      {contracts}

      {patterns}

      <div className="columns">
        <section id="traffic-listener" className="zone card" aria-labelledby="traffic-listener-title">
          <h3 id="traffic-listener-title">{label('ui.sources.listener')}</h3>
          <p id="reception-status" className={`status ${listener.status.kind}`} role="status">
            <span className="dot" aria-hidden="true" />
            {' '}{listener.status.text}
          </p>
          <ul className="protocols">
            {listener.protocols.map(protocol => (
              <li key={protocol.key}>
                <label>
                  <input type="checkbox" checked={protocol.received} disabled readOnly />
                  {' '}<span className="protocol-name">{protocol.name}</span>
                </label>
                {' '}<code className="address">{protocol.address}</code>
              </li>
            ))}
          </ul>

          <h4>{label('ui.sources.token')}</h4>
          <p className="token">
            <code id="team-token">{listener.token}</code>
            {' '}<button type="button" className="secondary" disabled title={label('ui.sources.rotateByAdministrator')}>
              {label('ui.sources.rotate')}
            </button>
          </p>

          <h4>{label('ui.sources.bodyAttributes')}</h4>
          <p className="attributes"><code>http.request.body.content</code>, <code>http.response.body.content</code></p>
          {listener.aliases.length > 0 ? (
            <p id="aliases" className="aliases">
              {label('ui.sources.aliases')}{' '}
              {listener.aliases.map(alias => (
                <span key={alias.key}>{alias.separator}<code>{alias.name}</code></span>
              ))}
            </p>
          ) : null}

          <h4>{label('ui.sources.reception')}</h4>
          <p id="reception-report" className="report">{listener.report}</p>

          <h4>{label('ui.sources.har')}</h4>
          <form id="har-import" className="har" onSubmit={har.submit}>
            <p className="har-intro">{label('ui.sources.har.intro')}</p>
            <p id="har-masking" className="masking" role="note">{label('ui.sources.har.masking')}</p>
            <span className="har-file">{label('ui.sources.har.file')}</span>
            {' '}<span className="har-pick">
              <label className="secondary pick">
                {label('ui.sources.har.choose')}
                {' '}<input id="har-file" type="file" accept=".har,.json,.gz,application/json"
                  onChange={event => har.choose(event.currentTarget.files?.[0] ?? null)} />
              </label>
              {' '}<code id="har-name">{har.fileName}</code>
            </span>
            {' '}<button type="submit" className="primary" disabled={har.submitDisabled}>{har.submitText}</button>
            {har.report ? <p id="har-report" className="report" role="status">{har.report}</p> : null}
          </form>

          <h4>{label('ui.sources.candidates')}</h4>
          {candidates ? (
            <>
              <label className="filter">
                {label('ui.ownership.filter')}
                {' '}<select id="candidates-filter" value={candidates.filter} onChange={event => candidates.setFilter(event.target.value)}>
                  {candidates.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
                </select>
              </label>
              <ul id="traffic-candidates" className="candidates">
                {candidates.rows.map(candidate => (
                  <li key={candidate.key} className="candidate">
                    <span className="api-cell">
                      <span className="chip">REST</span>
                      <span className="api">{candidate.api}</span>
                    </span>
                    {' '}<span className="count">{candidate.count}</span>
                    {candidate.ownership ? (
                      <span className={candidate.ownership.className} role="note" title={candidate.ownership.title}>
                        {candidate.ownership.chip}
                      </span>
                    ) : null}
                    <button type="button" className="primary" disabled={candidate.open.disabled} title={candidate.open.title}
                      aria-label={candidate.open.ariaLabel} onClick={candidate.open.run}>
                      {label('ui.sources.openCandidates')}
                    </button>
                  </li>
                ))}
                {candidates.empty ? <li className="empty">{candidates.empty}</li> : null}
              </ul>
            </>
          ) : null}
        </section>

        <section id="collector-configuration" className="zone card" aria-labelledby="collector-title">
          <h3 id="collector-title">{label('ui.sources.collector')}</h3>
          <p>{label('ui.sources.collector.intro')}</p>
          <pre className="configuration"><code>{vm.collector}</code></pre>
          <h4>{label('ui.sources.guardrails')}</h4>
          <label className="guardrail">
            <input type="checkbox" checked disabled readOnly />
            {' '}{label('ui.sources.guardrail.serverSpans')}
          </label>
        </section>
      </div>

      <section id="repositories" className="zone card repositories" aria-labelledby="repositories-title">
        <h3 id="repositories-title">{label('ui.sources.repositories')}</h3>
        <p className="intro">{label('ui.sources.repositories.intro')}</p>
        {repositories ? (
          <table aria-labelledby="repositories-title">
            <thead>
              <tr>
                <th scope="col">{label('ui.sources.repositories.provider')}</th>
                <th scope="col">{label('ui.sources.repositories.access')}</th>
                <th scope="col">{label('ui.sources.repositories.repository')}</th>
              </tr>
            </thead>
            <tbody>
              {repositories.map(repository => (
                <tr key={repository.key} className="repository">
                  <td className="provider">{repository.provider}</td>
                  <td className="access"><span className="granted">&#10003; {label('ui.sources.repositories.readWrite')}</span></td>
                  <td><code>{repository.name}</code></td>
                </tr>
              ))}
              {repositories.length === 0 ? (
                <tr><td colSpan={3} className="empty">{label('ui.sources.repositories.none')}</td></tr>
              ) : null}
            </tbody>
          </table>
        ) : null}
      </section>
    </section>
  );
};
