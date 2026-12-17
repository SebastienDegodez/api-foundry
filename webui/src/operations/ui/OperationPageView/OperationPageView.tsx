// The page of an API and of its operations (FR-103, FR-105, NFR-03), as the mock-up draws it
// (docs/portal/maquettes/portal-api.png): on the left, the name of the API and its operations by group, each by its verb in
// a chip and its path; in the middle, the way back to the catalogue (« Catalogue › api › group »), the operation chosen
// titled by its verb and path, its traffic counted, dated, and one table of the fields of its request (« Champ », « Type »,
// « Règle », and « Vu dans le trafic » once the operation was observed, EP-001-S11, never an alert), the services seen
// calling it in that traffic, dated (EP-003-S01), then its examples
// reviewed and delivered, each « relu et livré », and apart those the team's rule accepted, « accepté par la règle
// automatique, non relu » (EP-001-S07); a verified one « vérifié », with the badge « ✓ Rejoué dans Microcks » by its name and
// the day of its last test, the card titled « Exemples vérifiés » once all are (EP-001-S13); on the right, the card of the API with the date of the last pass
// (« ancienne » once stale) and its operations observed in the traffic counted, then the address of its mock with
// « Copier ». An operation the version in force no longer holds is said, with the way back to the page of the API. Once an
// operation is chosen, a dark card « Pour votre agent IA » under the mock offers « Copier le contexte pour un agent », the
// same page in Markdown (EP-002-S01), and the card of the mock « Essayer », which opens the panel of the trial of the
// operation on its mock under its examples (EP-001-S08). Read only; every expression is a row of the ViewModel.
import type { ReactNode } from 'react';
import type { ExampleLine } from '../../application/operations';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { VerbChip } from '../VerbChip/VerbChip';

// The panel « Essayer » of the operation chosen, once opened, which the screen builds (EP-001-S08).
export type OperationPageViewProps = { viewModel: OperationPageViewModel; trialPanel?: ReactNode };

// The items of a list of examples, each with its badge once verified, its kind, technique, provenance, standing, the day
// of its last test once verified, and its reviewer.
function exampleItems(lines: ExampleLine[]) {
  return lines.map(line => (
    <li key={line.key} className={line.verified ? 'verified' : undefined}>
      <code className="name">{line.name}</code>
      {line.badge ? <span className="badge">{line.badge}</span> : null}
      <span className="kind">{line.kind}</span>
      <span className="technique">{line.technique}</span>
      <span className="provenance">{line.provenance}</span>
      <span className="standing">{line.standing}</span>
      {line.replayed ? <span className="replayed">{line.replayed}</span> : null}
      <span className="by">{line.by}</span>
    </li>
  ));
}

export const OperationPageView = ({ viewModel: vm, trialPanel = null }: OperationPageViewProps) => {
  const { label } = vm;
  return (
    <section id="operations" aria-labelledby="operations-title">
      <div className="columns">
        <nav className="sidebar" aria-label={label('ui.operations.of', vm.name)}>
          <header>
            <p className="api">{vm.name}</p>
            {vm.card ? <p className="line">{vm.card}</p> : null}
          </header>
          {vm.groups.map(group => (
            <section key={group.name}>
              <h3>{group.name}</h3>
              <ul>
                {group.operations.map(operation => (
                  <li key={operation.key}>
                    <button type="button" className="entry" title={operation.operation} aria-current={operation.operation === vm.chosen ? 'page' : undefined}
                      onClick={() => vm.choose(operation.operation)}>
                      <VerbChip verb={operation.verb} />{operation.verb ? ' ' : null}<span className="path">{operation.path}</span>
                    </button>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </nav>
        <div className="page">
          <nav className="crumbs" aria-label={label('ui.operations.title')}>
            <button type="button" className="link" onClick={vm.back}>{label('ui.operations.catalogue')}</button>
            {' › '}
            {vm.chosen === null ? vm.name : <button type="button" className="link" onClick={vm.backToApi}>{vm.name}</button>}
            {vm.operation?.group ? ` › ${vm.operation.group}` : null}
          </nav>
          {vm.operation ? (
            <header className="title">
              <h3><VerbChip verb={vm.operation.verb} />{vm.operation.verb ? ' ' : null}<code className="path">{vm.operation.path}</code></h3>
              {vm.operation.name === vm.operation.key ? null : <p className="name">{vm.operation.name}</p>}
            </header>
          ) : null}
          {vm.operation?.description ? <p className="description">{vm.operation.description}</p> : null}
          {vm.notFound ? (
            <p className="not-found" role="alert">
              {vm.notFound}{' · '}
              <button type="button" className="link" onClick={vm.backToApi}>{label('ui.operations.backToApi', vm.name)}</button>
            </p>
          ) : null}
          {vm.card && vm.groups.length === 0 ? <p className="empty">{label('ui.operations.none')}</p> : null}
          {vm.card && vm.groups.length > 0 && vm.chosen === null ? <p className="empty">{label('ui.operations.choose')}</p> : null}
          {vm.operation ? (
            <article className="operation">
              <section className="fields card">
                <h4>{label('ui.operations.fields.title')}</h4>
                {vm.operation.traffic ? <p className={vm.operation.trafficStale ? 'traffic stale' : 'traffic'}>{vm.operation.traffic}</p> : null}
                {vm.operation.rows.length === 0 ? <p className="empty">{label('ui.operations.noField')}</p> : (
                  <table>
                    <thead>
                      <tr>
                        <th scope="col">{label('ui.operations.field')}</th>
                        <th scope="col">{label('ui.operations.type')}</th>
                        <th scope="col">{label('ui.operations.rule')}</th>
                        {vm.operation.seenColumn ? <th scope="col">{label('ui.operations.traffic.column')}</th> : null}
                      </tr>
                    </thead>
                    <tbody>
                      {vm.operation.rows.map(row => (
                        <tr key={row.key}>
                          <th scope="row">
                            <code>{row.name}</code>
                            {row.place ? <span className="place">{row.place}</span> : null}
                          </th>
                          <td className="type">{row.type}</td>
                          <td className="rule">{row.rule}</td>
                          {row.seen === null ? null : <td className="seen">{row.seen}</td>}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </section>
              {vm.operation.consumers ? (
                <section className="consumers card" aria-labelledby="consumers-title">
                  <h4 id="consumers-title">{label('ui.operations.consumers.title')}</h4>
                  <ul>
                    {vm.operation.consumers.lines.map(line => <li key={line}>{line}</li>)}
                  </ul>
                  <p className={vm.operation.consumers.stale ? 'seen stale' : 'seen'}>{vm.operation.consumers.seen}</p>
                </section>
              ) : null}
              <section className="examples card" aria-labelledby="examples-title">
                <h4 id="examples-title">{vm.operation.examples.title}</h4>
                {vm.operation.examples.subtitle ? <p className="subtitle">{vm.operation.examples.subtitle}</p> : null}
                {vm.operation.examples.reviewed.length === 0 ? <p className="no-example">{label('ui.operations.examples.none')}</p> : (
                  <ul className="reviewed">
                    {exampleItems(vm.operation.examples.reviewed)}
                  </ul>
                )}
                {vm.operation.examples.automatic.length === 0 ? null : (
                  <>
                    <h5>{label('ui.operations.examples.automaticTitle')}</h5>
                    <ul className="automatic">
                      {exampleItems(vm.operation.examples.automatic)}
                    </ul>
                  </>
                )}
              </section>
              {vm.trialOpen ? trialPanel : null}
            </article>
          ) : null}
        </div>
        <aside>
          <section className="card api">
            <h4>{label('ui.operations.card.title')}</h4>
            <h2 id="operations-title">{vm.name}</h2>
            {vm.card ? <p className="line">{vm.card}</p> : null}
            {vm.verified ? <p className={vm.stale ? 'verified stale' : 'verified'}>{vm.verified}</p> : null}
            {vm.traffic ? <p className={vm.trafficStale ? 'traffic stale' : 'traffic'}>{vm.traffic}</p> : null}
          </section>
          {vm.card ? (
            <section className="card mock">
              <h4>{label('ui.operations.mock')}</h4>
              {vm.mockUrl ? (
                <>
                  <p className="address">
                    <code>{vm.mockUrl}</code>
                    <button type="button" className="secondary small" onClick={vm.copy}>{label('ui.operations.copy')}</button>
                  </p>
                  {vm.copied ? <p className="copied" role="status">{label('ui.operations.copied')}</p> : null}
                  {vm.trial ? (
                    <button type="button" className="primary small try" aria-expanded={vm.trialOpen} onClick={vm.openTrial}>{label('ui.operations.try.open')}</button>
                  ) : null}
                </>
              ) : <p className="none">{label('ui.operations.noMock')}</p>}
            </section>
          ) : null}
          {vm.operation ? (
            <section className="card agent">
              <h4>{label('ui.operations.agent.title')}</h4>
              <p className="what">{label('ui.operations.agent.text')}</p>
              <button type="button" className="primary" onClick={vm.copyContext}>{label('ui.operations.context.copy')}</button>
              {vm.contextCopied ? <p className="copied" role="status">{label('ui.operations.context.copied')}</p> : null}
            </section>
          ) : null}
        </aside>
      </div>
    </section>
  );
};
