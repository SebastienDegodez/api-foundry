import { FilePicker } from '../../app/FilePicker';
import type { GenerateViewModel } from './useGenerateViewModel';

export type GenerateViewProps = { viewModel: GenerateViewModel };

const KINDS = [
  { value: 'contract-examples', title: 'ui.generate.contractExamples' },
  { value: 'traffic-contract', title: 'ui.generate.trafficContract' }
];

// The Generate screen (PRD §19, Générer): markup only, everything it shows comes ready from the ViewModel.
export const GenerateView = ({ viewModel }: GenerateViewProps) => {
  const { label, kind, needs, protocols, traffic, actions, contract, scenarios, techniques } = viewModel;
  return (
    <section className="generate" aria-labelledby="generate-heading">
      <header className="intro">
        <h2 id="generate-heading">{label('ui.generate.heading')}</h2>
        <p>{label('ui.generate.intro')}</p>
      </header>

      <div className="kinds" role="radiogroup" aria-label={label('ui.generate.kinds')}>
        {KINDS.map(entry => (
          <div key={entry.value} className={`kind${kind === entry.value ? ' selected' : ''}`}
            onClick={() => viewModel.chooseKind(entry.value)}>
            <span className="kind-name">
              <input type="radio" name="kind" value={entry.value} checked={kind === entry.value}
                aria-labelledby={`kind-${entry.value}`} onChange={() => viewModel.chooseKind(entry.value)} />
              <span id={`kind-${entry.value}`}>{label(entry.title)}</span>
            </span>
            {' '}<span className="line"><strong>{label('ui.generate.from')}</strong> {label(`${entry.title}.from`)}</span>
            {' '}<span className="line"><strong>{label('ui.generate.gives')}</strong> {label(`${entry.title}.gives`)}</span>
            {' '}<span className="chip">{label('ui.generate.noAi')}</span>
          </div>
        ))}
      </div>

      <section id="generation-needs" className="card zone" aria-labelledby="generation-needs-title">
        <h3 id="generation-needs-title">{label('ui.generate.needs')}</h3>
        <div className="table-scroll">
          <table className="zone-table">
            <thead>
              <tr>
                <th>{label('ui.generate.needs.result')}</th>
                <th>{label('ui.generate.needs.contract')}</th>
                <th>{label('ui.generate.needs.gherkin')}</th>
                <th>{label('ui.generate.needs.traffic')}</th>
                <th>{label('ui.generate.needs.ai')}</th>
                <th>{label('ui.generate.needs.where')}</th>
              </tr>
            </thead>
            <tbody>
              {needs.map(need => (
                <tr key={need.key} data-result={need.key}>
                  <td>{need.result}</td>
                  {need.cells.map((cell, index) => <td key={index}>{cell}</td>)}
                  <td>{need.goes}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section id="protocols" className="protocols" aria-labelledby="protocols-title">
        <h3 id="protocols-title">{label('ui.generate.protocols')}</h3>
        <p className="rule">{label('ui.generate.protocols.rule')}</p>
        <div className="card zone table-scroll">
          <table className="zone-table">
            <thead>
              <tr>
                <th>{label('ui.generate.protocols.protocol')}</th>
                <th>{label('ui.generate.protocols.contract')}</th>
                <th>{label('ui.generate.protocols.fromContract')}</th>
                <th>{label('ui.generate.protocols.fromTraffic')}</th>
                <th>{label('ui.generate.protocols.workflows')}</th>
                <th>{label('ui.generate.protocols.phase')}</th>
              </tr>
            </thead>
            <tbody>
              {protocols.map(row => (
                <tr key={row.protocol} data-protocol={row.tone}>
                  <td className="protocol-cell">
                    <span className={`protocol ${row.tone}`}>{row.protocol}</span> <code className="api">{row.api}</code>
                  </td>
                  <td>{row.contract}</td>
                  {[row.fromContract, row.fromTraffic].map((capacity, index) => (
                    <td key={index}>
                      <span className={capacity.yes ? 'yes' : 'aside'}>
                        {capacity.yes ? `✓ ${capacity.text}` : capacity.text}
                      </span>
                      {' '}{capacity.detail ? <span className="detail">{capacity.detail}</span> : null}
                    </td>
                  ))}
                  <td>{row.workflows}</td>
                  <td><span className={`phase${row.later ? ' later' : ''}`}>{row.phase}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <p className="footnote">{label('ui.generate.protocols.mcp')}</p>
      </section>

      {kind === 'traffic-contract' ? (
        <>
          <div className="settings-heading">
            <h3>{label('ui.trafficContract.settings')}</h3>
            <div className="actions">
              <button id="traffic-preview" type="button" className="secondary" disabled={traffic.previewDisabled}
                onClick={traffic.previewContract}>
                {label('ui.trafficContract.preview')}
              </button>
              {traffic.download ? (
                <a id="traffic-download" className="primary" data-download href={traffic.download}>
                  {label('ui.trafficContract.download')}
                </a>
              ) : null}
            </div>
          </div>

          <section className="card">
            <h4>{label('ui.trafficContract.step.flow')}</h4>
            <label htmlFor="traffic-flow">{label('ui.trafficContract.flow')}</label>
            {' '}<select className="foundry-select" id="traffic-flow" value={traffic.flow} onChange={event => traffic.selectFlow(event.target.value)}>
              <option value="">{label('ui.trafficContract.chooseFlow')}</option>
              {traffic.flows.map(name => <option key={name} value={name}>{name}</option>)}
            </select>
            {traffic.noFlow ? <p id="traffic-no-flow" className="status">{label('ui.trafficContract.noFlow')}</p> : null}
            <p className="zone-hint">{label('ui.trafficContract.hint')}</p>
          </section>

          {traffic.preview ? (
            <section id="traffic-contract" className="card preview" aria-labelledby="traffic-contract-title">
              <h4 id="traffic-contract-title">{traffic.preview.title}</h4>
              <p className="caption">{traffic.preview.algorithms}</p>
              {traffic.preview.operations.length === 0 ? (
                <p id="traffic-contract-empty" className="status">{label('ui.trafficContract.empty')}</p>
              ) : null}
              {traffic.preview.operations.map(operation => (
                <article key={operation.key} className="operation" data-operation={operation.key}>
                  <p className="operation-name">
                    <span className="method">{operation.method}</span> <code className="path">{operation.path}</code>
                    {' '}<span className="calls">{operation.calls}</span>
                  </p>
                  {operation.fields.length > 0 ? (
                    <table>
                      <thead>
                        <tr>
                          <th>{label('ui.trafficContract.field')}</th>
                          <th>{label('ui.trafficContract.place')}</th>
                          <th>{label('ui.trafficContract.presence')}</th>
                          <th>{label('ui.trafficContract.types')}</th>
                        </tr>
                      </thead>
                      <tbody>
                        {operation.fields.map(field => (
                          <tr key={field.key} data-field={field.key}>
                            <td><code>{field.path}</code></td>
                            <td>{field.place}</td>
                            <td className="presence">{field.presence}</td>
                            <td>
                              {field.conflict
                                ? <span className="conflict">{field.conflict}</span>
                                : <span className="types">{field.types}</span>}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  ) : null}
                </article>
              ))}
              {traffic.preview.toConfirm.length > 0 ? (
                <>
                  <p className="caption">{label('ui.trafficContract.toConfirm')}</p>
                  <ul id="traffic-contract-to-confirm">
                    {traffic.preview.toConfirm.map(pattern => (
                      <li key={pattern.key}><code>{pattern.text}</code> · {pattern.calls}</li>
                    ))}
                  </ul>
                </>
              ) : null}
              {traffic.preview.leftOut ? <p className="status">{traffic.preview.leftOut}</p> : null}
              {traffic.preview.unread.length > 0 ? (
                <ul id="traffic-contract-unread" className="unread">
                  {traffic.preview.unread.map(omission => (
                    <li key={omission.kind} data-unread={omission.kind}>{omission.text}</li>
                  ))}
                </ul>
              ) : null}
              <p className="caption">{label('ui.trafficContract.checks')}</p>
              <ul id="traffic-contract-checks" className="checks">
                {traffic.preview.checks.map(check => (
                  <li key={check.check} data-check={check.check} className={check.outcome}>
                    <span>{check.name}</span> <strong>{check.result}</strong>
                    {' '}{check.findings.map((finding, index) => <span key={index} className="finding">{finding}</span>)}
                  </li>
                ))}
              </ul>
              <p className="caption">{label('ui.trafficContract.document')}</p>
              <pre id="traffic-contract-document" className="command">{traffic.preview.document}</pre>
            </section>
          ) : null}
        </>
      ) : (
        <>
          <div className="settings-heading">
            <h3>{label('ui.generate.settings')}</h3>
            <div className="actions">
              <button id="regenerate-ai" type="button" className="secondary" disabled={actions.regenerateDisabled}
                title={actions.regenerateTitle} onClick={actions.regenerate}>
                {label('ui.generate.regenerateAi')}
              </button>
              {' '}<button id="generate" type="button" className="primary" disabled={actions.generateDisabled}
                title={actions.generateTitle} onClick={actions.generate}>
                {label('ui.generate')}
              </button>
            </div>
          </div>

          <div className="steps">
            <section className="card">
              <h4 id="step-contract">{label('ui.generate.step.contract')}</h4>
              <label htmlFor="contract">{label('ui.contract')}</label>
              {' '}<FilePicker id="contract" key={contract.fileInputKey} accept=".yaml,.yml,.json"
                chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
                onChoose={files => contract.loadFile(files[0] ?? null)} />
              <label htmlFor="microcks-filter">{label('ui.ownership.filter')}</label>
              {' '}<select className="foundry-select" id="microcks-filter" value={contract.filter} onChange={event => contract.chooseFilter(event.target.value)}>
                {contract.filters.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
              </select>
              {' '}<label htmlFor="microcks-api">{label('ui.microcks.api')}</label>
              {' '}<select className="foundry-select" id="microcks-api" value={contract.chosenIndex} onChange={event => contract.chooseApi(event.target.value)}>
                <option value="">{label('ui.microcks.choose')}</option>
                {contract.apis.map(option => <option key={option.text} value={option.value}>{option.text}</option>)}
              </select>
              {contract.noneShown ? <p id="microcks-empty" className="status">{label('ui.ownership.none')}</p> : null}
              {contract.ownership ? (
                <p id="api-ownership" className={`ownership ${contract.ownership.tone}`} role="note">
                  {contract.ownership.title}
                </p>
              ) : null}
              <p id="microcks-status" className="status" role="status">{contract.microcksStatus}</p>
              <p id="overview" className="overview" role="status">{contract.overview}</p>
            </section>

            <section className="card" aria-labelledby="step-scenarios">
              <h4 id="step-scenarios">{label('ui.generate.step.scenarios')}</h4>
              <ul id="scenario-files" className="scenario-files">
                {scenarios.rows.map(entry => (
                  <li key={entry.path} className={`feature ${entry.state}`} data-feature={entry.path}>
                    {entry.state === 'accepted' ? (
                      <>
                        <label className="check">
                          <input type="checkbox" checked={entry.chosen} onChange={() => scenarios.toggle(entry.path)} />
                          <code>{entry.path}</code>
                        </label>
                        <p className="feature-summary">{entry.summary}</p>
                      </>
                    ) : (
                      <>
                        <code className="feature-path">{entry.path}</code>
                        <p className={entry.state === 'refused' ? 'feature-refusal' : 'feature-summary'}
                          role={entry.state === 'refused' ? 'alert' : undefined}>{entry.summary}</p>
                      </>
                    )}
                  </li>
                ))}
              </ul>
              <label className={`drop${scenarios.ready ? '' : ' disabled'}`}>
                <span>{label('ui.generate.scenarios.drop')}</span>
                {' '}<input id="features" key={scenarios.inputKey} type="file" accept=".feature" multiple disabled={!scenarios.ready}
                  aria-label={label('ui.generate.scenarios.files')}
                  onChange={event => scenarios.attach([...(event.target.files ?? [])])} />
              </label>
              {scenarios.hint === 'chooseContract' ? (
                <p className="zone-hint">{label('ui.generate.scenarios.chooseContract')}</p>
              ) : null}
              {scenarios.hint === 'techniques' ? (
                <p id="scenarios-techniques" className="zone-hint">{label('ui.generate.scenarios.techniques')}</p>
              ) : null}
            </section>

            <section className="card">
              <h4 id="step-techniques">{label('ui.generate.step.techniques')}</h4>
              <fieldset id="techniques">
                <legend>{label('ui.techniques')}</legend>
                {techniques.items.map(technique => (
                  <label key={technique.code} className="check">
                    <input type="checkbox" name="technique" value={technique.code} checked={technique.checked}
                      onChange={() => techniques.toggle(technique.code)} />
                    <span>{technique.label}</span>
                  </label>
                ))}
              </fieldset>
              <p className="caption">{label('ui.generate.valueSources')}</p>
              <p className="sources">{label('ui.generate.valueSources.order')}</p>
              <p className="caption">{label('ui.generate.seed')}</p>
              <p className="seed">{techniques.seed}</p>
            </section>

            <section className="card">
              <h4 id="step-output">{label('ui.generate.step.output')}</h4>
              <p className="option chosen"><span className="dot" aria-hidden="true"></span>{label('ui.generate.output.zip')}</p>
              <p className="hint">{label('ui.generate.output.zip.hint')}</p>
              <p className="option later"><span className="ring" aria-hidden="true"></span>{label('ui.generate.output.pullRequest')}</p>
              <p className="hint">{label('ui.generate.output.pullRequest.hint')}</p>
              <p className="caption">{label('ui.generate.pipeline')}</p>
              <pre className="command">{viewModel.pipelineCommand}</pre>
            </section>
          </div>
        </>
      )}
    </section>
  );
};
