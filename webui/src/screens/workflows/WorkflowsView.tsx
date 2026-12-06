import { FilePicker } from '../../app/FilePicker';
import { Fragment } from 'react';
import type { LinksSection, WorkflowsViewModel } from './useWorkflowsViewModel';

export type WorkflowsViewProps = { viewModel: WorkflowsViewModel };

// The Workflows screen (PRD §19, Workflows): markup only, everything it shows comes ready from the ViewModel.
export const WorkflowsView = ({ viewModel: vm }: WorkflowsViewProps) => {
  const { label, gherkin, arazzo, traffic, detail, correlation } = vm;
  return (
    <section id="workflows" className="workflows" aria-label={label('ui.tab.workflows')}>
      <header className="zone heading">
        <div>
          <h2>{label('ui.workflows.title')}</h2>
          <p>{label('ui.workflows.intro')}</p>
        </div>
        <div className="ways">
          {vm.ways.map(way => (
            <button key={way.key} type="button" id={way.id} className={way.className} aria-expanded={way.expanded}
              disabled={way.disabled} onClick={way.toggle}>{way.text}</button>
          ))}
        </div>
      </header>

      {gherkin ? (
        <section id="gherkin-sources" className="card" aria-labelledby="gherkin-sources-title">
          <h3 id="gherkin-sources-title">{label('ui.workflows.fromGherkin')}</h3>
          <p className="intro">{label('ui.workflows.sources.intro')}</p>
          <label htmlFor="workflow-contract">{label('ui.workflows.contract')}</label>
          {' '}<FilePicker id="workflow-contract" accept=".yaml,.yml,.json" disabled={gherkin.contract.disabled}
            chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
            onChoose={files => gherkin.contract.choose(files[0] ?? null)} />
          <label htmlFor="workflow-features">{label('ui.workflows.features')}</label>
          {' '}<FilePicker id="workflow-features" accept=".feature" multiple disabled={gherkin.features.disabled}
            chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
            onChoose={files => gherkin.features.choose(files)} />
          <p>
            <button type="button" id="build-workflows" className="primary" disabled={gherkin.build.disabled}
              onClick={gherkin.build.run}>{label('ui.workflows.build')}</button>
          </p>
        </section>
      ) : null}

      {arazzo ? (
        <section id="arazzo-sources" className="card" aria-labelledby="arazzo-sources-title">
          <h3 id="arazzo-sources-title">{label('ui.workflows.fromArazzo')}</h3>
          <p className="intro">{label('ui.workflows.arazzo.intro')}</p>
          <label htmlFor="arazzo-contract">{label('ui.workflows.contract')}</label>
          {' '}<FilePicker id="arazzo-contract" accept=".yaml,.yml,.json" disabled={arazzo.contract.disabled}
            chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
            onChoose={files => arazzo.contract.choose(files[0] ?? null)} />
          <label htmlFor="arazzo-document">{label('ui.workflows.arazzo.file')}</label>
          {' '}<FilePicker id="arazzo-document" accept=".yaml,.yml,.json" disabled={arazzo.document.disabled}
            chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
            onChoose={files => arazzo.document.choose(files[0] ?? null)} />
          <p>
            <button type="button" id="complete-examples" className="primary" disabled={arazzo.complete.disabled}
              onClick={arazzo.complete.run}>{label('ui.workflows.arazzo.complete')}</button>
          </p>
        </section>
      ) : null}

      {traffic ? (
        <section id="traffic-sources" className="card" aria-labelledby="traffic-sources-title">
          <h3 id="traffic-sources-title">{label('ui.workflows.fromTraffic')}</h3>
          <p className="intro">{label('ui.workflows.traffic.intro')}</p>
          <label htmlFor="traffic-contract">{label('ui.workflows.contract')}</label>
          {' '}<FilePicker id="traffic-contract" accept=".yaml,.yml,.json" disabled={traffic.contract.disabled}
            chooseText={label('ui.sources.har.choose')} noneText={label('ui.sources.har.none')}
            onChoose={files => traffic.contract.choose(files[0] ?? null)} />
          <p>
            <button type="button" id="build-traffic-workflows" className="primary" disabled={traffic.build.disabled}
              onClick={traffic.build.run}>{label('ui.workflows.traffic.build')}</button>
          </p>
        </section>
      ) : null}

      <div className="zones">
        <section id="workflow-documents" className="card" aria-labelledby="workflow-documents-title">
          <h3 id="workflow-documents-title">{label('ui.workflows.documents')}</h3>
          {vm.documents.length === 0 ? (
            <p className="intro">{label('ui.workflows.none')}</p>
          ) : (
            <div className="scroll">
              <table>
                <thead>
                  <tr>
                    <th>{label('ui.workflows.workflow')}</th>
                    <th>{label('ui.workflows.builtFromHeader')}</th>
                    <th className="number">{label('ui.workflows.steps')}</th>
                    <th>{label('ui.workflows.status')}</th>
                  </tr>
                </thead>
                <tbody>
                  {vm.documents.map(row => (
                    <tr key={row.key ?? row.workflowId} data-scenario={row.scenario} data-workflow={row.workflowId} aria-selected={row.selected}>
                      <td>
                        <button type="button" className="document" onClick={row.choose}>
                          <span className="badge">ARAZZO</span> <span className="name">{row.name}</span>
                        </button>
                        {' '}{row.selected ? <span className="selected">{label('ui.workflows.selected')}</span> : null}
                      </td>
                      <td className="built-from">{row.builtFrom}</td>
                      <td className="number">{row.steps}</td>
                      <td className={`status ${row.status}`}>{row.statusText}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
          {vm.unread.map((line, index) => <p key={index} className="unread">{line}</p>)}
        </section>

        {detail ? (
          <section id="workflow-detail" className="card" aria-labelledby="workflow-detail-title">
            <h3 id="workflow-detail-title">{detail.title}</h3>
            <p className="chips">
              {detail.validated ? <span className="chip" id="structure-validated">{label('ui.workflows.validated')}</span> : null}
              <span className="chip warning">{label('ui.workflows.notInMicrocks')}</span>
              {' '}{detail.needsReview ? <span className="chip warning" id="needs-review">{label('ui.workflows.needsReview')}</span> : null}
            </p>
            <ol className="steps">
              {detail.steps.map(step => (
                <li key={step.position} className={`step${step.flag ? ' flagged' : ''}`}>
                  <span className="position">{step.position}</span>
                  <div>
                    {step.flag ? (
                      <>
                        <p className="text">{step.text}</p>
                        <p className="flag" data-flag={step.flag}>! {step.flagText}</p>
                      </>
                    ) : (
                      <>
                        <code className="operation">{step.method} {step.path}</code>
                        <p className="example">
                          {step.example}
                          {step.reuse ? <>{' '}<span className={`chip reuse ${step.reuse}`}>{step.reuseText}</span></> : null}
                        </p>
                        {(step.values ?? []).map((value, index) => <p key={index} className="value">{value}</p>)}
                        {(step.inputs ?? []).map((input, index) => <p key={index} className="input">{input}</p>)}
                        {(step.outputs ?? []).map((output, index) => <code key={index} className="output">{output}</code>)}
                        {step.criteria ? <p className="criteria">{step.criteria}</p> : null}
                      </>
                    )}
                  </div>
                </li>
              ))}
            </ol>
            {detail.variants.length ? (
              <section id="workflow-variants" aria-labelledby="workflow-variants-title">
                <h4 id="workflow-variants-title">{label('ui.workflows.variants')}</h4>
                <ul>{detail.variants.map((variant, index) => <li key={index}>{variant}</li>)}</ul>
              </section>
            ) : null}
            {detail.outcome.kind === 'completion' ? (
              detail.outcome.review ? (
                <p className="actions">
                  <button type="button" id="review-arazzo-examples" className="primary"
                    onClick={detail.outcome.review.run}>{label('ui.workflows.arazzo.review')}</button>
                </p>
              ) : (
                <p className="intro" id="nothing-new">{label('ui.workflows.arazzo.nothingNew')}</p>
              )
            ) : detail.outcome.kind === 'built' ? (
              <>
                <p className="actions">
                  <button type="button" id="preview-workflow" className="primary" aria-expanded={detail.outcome.preview.expanded}
                    onClick={detail.outcome.preview.toggle}>{label('ui.workflows.preview')}</button>
                  {' '}<button type="button" id="download-workflow" className="secondary" disabled={detail.outcome.preview.download.disabled}
                    onClick={detail.outcome.preview.download.run}>{label('ui.workflows.download')}</button>
                </p>
                {detail.outcome.preview.shown ? (
                  <section id="workflow-preview" aria-labelledby="workflow-preview-title">
                    <h4 id="workflow-preview-title">{detail.outcome.preview.shown.title}</h4>
                    <table id="workflow-checks">
                      <tbody>
                        {detail.outcome.preview.shown.checks.map(check => (
                          <tr key={check.check} data-check={check.check}>
                            <td>{check.name}</td>
                            <td className={`outcome ${check.outcome}`}>{check.result}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                    <pre id="workflow-document">{detail.outcome.preview.shown.document}</pre>
                    {detail.outcome.preview.shown.links ? <ContractLinks links={detail.outcome.preview.shown.links} label={label} /> : null}
                  </section>
                ) : null}
              </>
            ) : (
              <p className="status not-built">{label('ui.workflows.notBuilt')}</p>
            )}
          </section>
        ) : null}
      </div>

      <section id="workflow-correlation" className="card" aria-labelledby="workflow-correlation-title">
        <h3 id="workflow-correlation-title">{label('ui.workflows.correlation')}</h3>
        <p className="chips"><span className="chip warning">{label('ui.workflows.correlation.proposed')}</span></p>
        <p className="intro">{label('ui.workflows.correlation.intro')}</p>
        <label htmlFor="correlation-header" className="caps">{label('ui.workflows.correlation.header')}</label>
        {' '}<input id="correlation-header" type="text" className="field" spellCheck="false" autoComplete="off"
          placeholder={correlation.placeholder} value={correlation.header.value} disabled={correlation.header.disabled}
          onChange={event => correlation.header.set(event.target.value)} />
        <div className="fallback">
          <input id="trace-fallback" type="checkbox" checked={correlation.traceFallback.checked} disabled={correlation.traceFallback.disabled}
            onChange={event => correlation.traceFallback.set(event.target.checked)} />
          <div>
            <label htmlFor="trace-fallback" className="plain">{label('ui.workflows.correlation.fallback')}</label>
            <p className="hint">{label('ui.workflows.correlation.fallbackHint')}</p>
          </div>
        </div>
      </section>
    </section>
  );
};

// The links deduced from traffic that the workflows chain, proposed to the contract with their diff (E3.7).
const ContractLinks = ({ links, label }: { links: LinksSection; label: WorkflowsViewModel['label'] }) => (
  <section id="contract-links" aria-labelledby="contract-links-title">
    <h4 id="contract-links-title">{links.title}
      <span className="lines"><span className="added-count">+{links.added}</span> <span className="removed-count">−{links.removed}</span></span></h4>
    <p className="intro">{label('ui.workflows.links.intro')}</p>
    <ul id="contract-links-added">{links.links.map((link, index) => <li key={index}>{link}</li>)}</ul>
    {links.refused.length ? (
      <>
        <p className="unread">{label('ui.workflows.links.refused')}</p>
        <ul id="contract-links-refused">{links.refused.map((link, index) => <li key={index}>{link}</li>)}</ul>
      </>
    ) : null}
    {links.hunks.length ? (
      <>
        <pre id="contract-links-diff">
          {links.hunks.map((hunk, at) => (
            <Fragment key={at}>
              <div className="hunk">{hunk.header}</div>
              {hunk.lines.map((line, index) => <div key={index} className={line.kind}>{line.text}</div>)}
            </Fragment>
          ))}
        </pre>
        <p className="actions">
          <button type="button" id="download-contract-links" className="secondary" disabled={links.download.disabled}
            onClick={links.download.run}>{label('ui.workflows.links.download')}</button>
        </p>
      </>
    ) : null}
  </section>
);
