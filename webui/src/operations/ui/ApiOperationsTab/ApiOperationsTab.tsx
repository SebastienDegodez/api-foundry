import { Fragment, type ReactNode } from 'react';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { AccessLine } from '../../../shared/AccessLine/AccessLine';
import { AnswerList } from '../../../shared/AnswerList/AnswerList';
import { FieldMeaning } from '../../../shared/FieldMeaning/FieldMeaning';
import { FieldName } from '../../../shared/FieldName/FieldName';
import { ApiMenuItem } from '../ApiMenuItem/ApiMenuItem';
import { ExampleItems } from '../ExampleItems/ExampleItems';
import { ExampleTabs } from '../ExampleTabs/ExampleTabs';
import { VerbChip } from '../VerbChip/VerbChip';

// « Opérations »: the operations of the API on the left, the operation chosen in the middle, the card of the API, its mock,
// its recette address, which app/ builds, and its context for an agent on the right. The operation of an Events API shows its
// channel, and that of a GraphQL API or of a gRPC service what its contract says, which the screen builds, in place of the fields of a request, without
// context for an agent; an Events API has no mock to call, and the page of a GraphQL API or of a gRPC service lists its
// operations until one is chosen. The mock of a gRPC service answers at an address Foundry does not know, which the card says.
export const ApiOperationsTab = ({ vm, trialPanel, protocolPanel = null, recettePanel = null }: { vm: OperationPageViewModel; trialPanel: ReactNode; protocolPanel?: ReactNode; recettePanel?: ReactNode }) => {
  const { label } = vm;
  const byProtocol = vm.events || vm.graphQl || vm.grpc;
  const listed = vm.graphQl || vm.grpc;
  return (
    <div className="columns">
      <nav id="api-operations-menu" className="sidebar" aria-label={label('ui.operations.of', vm.name)}>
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
                  <ApiMenuItem vm={vm} operation={operation} />
                </li>
              ))}
            </ul>
          </section>
        ))}
      </nav>
      <div className="page">
        {vm.operation ? (
          <header className="title">
            <h3><VerbChip verb={vm.operation.verb} />{vm.operation.verb ? ' ' : null}<code className="path">{vm.operation.path}</code></h3>
            {vm.operation.name === vm.operation.key ? null : <p className="name">{vm.operation.name}</p>}
          </header>
        ) : null}
        {vm.operation?.description ? <p className="description">{vm.operation.description}</p> : null}
        {vm.operation?.access ? <AccessLine label={label} access={vm.operation.access} /> : null}
        {vm.notFound ? (
          <p className="not-found" role="alert">
            {vm.notFound}{' · '}
            <button type="button" className="link" onClick={vm.backToApi}>{label('ui.operations.backToApi', vm.name)}</button>
          </p>
        ) : null}
        {vm.card && vm.groups.length === 0 && !listed ? <p className="empty">{label('ui.operations.none')}</p> : null}
        {vm.card && vm.groups.length > 0 && vm.chosen === null && !listed ? <p className="empty">{label('ui.operations.choose')}</p> : null}
        {byProtocol ? protocolPanel : null}
        {vm.operation && !byProtocol ? (
          <article className="operation">
            <section className="fields card" aria-labelledby="fields-title">
              <header>
                <h4 id="fields-title">{label('ui.operations.fields.title')}</h4>
                <p className="divergences">{vm.operation.divergences}</p>
              </header>
              {vm.operation.traffic ? <p className={vm.operation.trafficStale ? 'traffic stale' : 'traffic'}>{vm.operation.traffic}</p> : null}
              {vm.operation.awaitsMeanings ? <p className="empty">{label('ui.operations.meaning.unknown')}</p> : null}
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
                      <Fragment key={row.key}>
                        <tr>
                          <th scope="row">
                            <FieldName name={row.name} deprecated={row.meaning.deprecated} />
                            {row.place ? <span className="place">{row.place}</span> : null}
                            {row.added ? <span className="added">{row.added}</span> : null}
                          </th>
                          <td className="type">{row.type}</td>
                          <td className="rule">{row.rule}</td>
                          {row.seen === null ? null : <td className="seen">{row.seen}</td>}
                        </tr>
                        <FieldMeaning label={label} meaning={row.meaning} columns={vm.operation?.seenColumn ? 4 : 3} />
                      </Fragment>
                    ))}
                  </tbody>
                </table>
              )}
            </section>
            {vm.operation.answers ? (
              <section className="card" aria-labelledby="answers-title">
                <h4 id="answers-title">{label('ui.operations.answers')}</h4>
                <AnswerList label={label} labelledBy="answers-title" operation={vm.operation.key} answers={vm.operation.answers} />
              </section>
            ) : null}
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
              {vm.exampleTabs ? (
                <ExampleTabs label={label} operation={vm.operation.name} view={vm.exampleTabs} show={vm.showExample} showAll={vm.showAllExamples} />
              ) : <p className="no-example">{label('ui.operations.examples.none')}</p>}
              {vm.operation.examples.automatic.length === 0 ? null : (
                <>
                  <h5>{label('ui.operations.examples.automaticTitle')}</h5>
                  <ul className="automatic">
                    <ExampleItems lines={vm.operation.examples.automatic} />
                  </ul>
                </>
              )}
            </section>
            {vm.trialOpen ? trialPanel : null}
          </article>
        ) : null}
      </div>
      <aside>
        <section className="card api" aria-labelledby="api-card-title">
          <h4 id="api-card-title">{label('ui.operations.card.title')}</h4>
          {vm.cardFacts.length > 0 ? (
            <dl>
              {vm.cardFacts.map(fact => (
                <div key={fact.key} className={fact.stale ? `${fact.key} stale` : fact.key}>
                  <dt>{fact.term}</dt>
                  <dd>{fact.detail ?? '–'}</dd>
                </div>
              ))}
            </dl>
          ) : null}
          {vm.contract ? <a className="secondary small contract" href={vm.contract} data-download="" download>{label('ui.api.contract.download')}</a> : null}
        </section>
        {vm.card && !vm.events ? (
          <section className="card mock">
            <h4 id="api-mock-title">{label('ui.operations.mock')}</h4>
            {vm.mockUrl ? (
              <>
                <p className="address">
                  <code>{vm.mockUrl}</code>
                  <button type="button" className="secondary small" onClick={vm.copy}>{label('ui.operations.copy')}</button>
                </p>
                {vm.operation?.mockSkipsAccess ? <p className="unchecked">{label('ui.operations.access.mock')}</p> : null}
                {vm.copied ? <p className="copied" role="status">{label('ui.operations.copied')}</p> : null}
                {vm.trial ? (
                  <button type="button" className="primary small try" aria-expanded={vm.trialOpen} onClick={vm.openTrial}>{label('ui.operations.try.open')}</button>
                ) : null}
              </>
            ) : <p className="none">{label(vm.grpc ? 'ui.grpc.mock.address' : 'ui.operations.noMock')}</p>}
            {vm.microcksUrl ? <a className="secondary small microcks" href={vm.microcksUrl} target="_blank" rel="noopener noreferrer">{label('ui.operations.openInMicrocks')}</a> : null}
          </section>
        ) : null}
        {vm.card ? recettePanel : null}
        {vm.operation && !byProtocol ? (
          <section className="card agent">
            <h4 id="api-agent-title">{label('ui.operations.agent.title')}</h4>
            <p className="what">{label('ui.operations.agent.text')}</p>
            <button type="button" className="primary" onClick={vm.copyContext}>{label('ui.operations.context.copy')}</button>
            {vm.contextCopied ? <p className="copied" role="status">{label('ui.operations.context.copied')}</p> : null}
          </section>
        ) : null}
      </aside>
    </div>
  );
};
