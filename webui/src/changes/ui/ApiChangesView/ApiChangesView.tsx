// The « Changements » page of an API (FR-301, NFR-03): the way back to the catalogue, the name of the API, then each
// version a pull request proposes, the most recent first: « v2.4.1 → v3.0.0 », its pull request (or « fusionnée le »),
// « comparée le », its replay pull request and its examples (FR-302), and one table of its changes, grouped by operation,
// each with the verdict of diff.classifier v1, the services seen calling the operation in the traffic (FR-303) and what the replay test launched in Microcks found, « Impact rejoué » (FR-302); under the name, « vérifiée le », « ancienne » beyond the threshold, and the link to the page in Markdown for an agent (FR-201); under
// each breaking change its migration guide published, with its calls and « relu par … le … », or « guide de migration non publié » (FR-304);
// under the table, « Migrer depuis votre poste » when something breaks (FR-505);
// under the link, the subscription of the caller's team (FR-303): each one with « Retirer l'abonnement », and « Déclarer un
// abonnement » to the whole API or one operation. For an Events API, what Foundry compares is said first, each channel stands for an
// operation with its direction, what was not compared is listed, and nothing is replayed; for a GraphQL API alike, with the types its operations use; for a gRPC service alike, with the
// messages its methods use, what each change does to the exchanges and to the code of a client, and the name of the service its next version is. Every expression is a row of the ViewModel: the view classifies and
// reclassifies nothing.
import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import { MigrationPanel } from '../MigrationPanel/MigrationPanel';
import type { ApiChangesViewModel } from '../useApiChangesViewModel/useApiChangesViewModel';

export type ApiChangesViewProps = { viewModel: ApiChangesViewModel };

export const ApiChangesView = ({ viewModel: vm }: ApiChangesViewProps) => {
  const { label } = vm;
  return (
    <section id="changes" aria-labelledby="changes-title">
      <nav className="crumbs" aria-label={label('ui.changes.title')}>
        <button type="button" className="link" onClick={vm.back}>{label('ui.changes.catalogue')}</button> › {label('ui.changes.title')} › {vm.name}
      </nav>
      <h2 id="changes-title">{vm.name}</h2>
      {vm.verification ? (
        <p className="verified">
          {vm.verification.text}
          {vm.verification.stale ? <> · <span className="stale">{vm.verification.stale}</span></> : null}
        </p>
      ) : null}
      <p className="agents"><a href={vm.contextUrl}>{label('ui.changes.context')}</a></p>
      {vm.subscription ? (
        <section className="subscription" aria-labelledby="subscription-title">
          <h3 id="subscription-title">{label('ui.changes.subscription')}</h3>
          {vm.subscription.mine.length > 0 ? (
            <ul>
              {vm.subscription.mine.map(line => (
                <li key={line.key}>
                  <span>{line.text}</span>
                  <ChangeButton className="secondary small" aria-label={line.withdraw} disabled={vm.busy} onClick={() => vm.withdraw(line.operation)}>
                    {label('ui.changes.subscription.withdraw')}
                  </ChangeButton>
                </li>
              ))}
            </ul>
          ) : null}
          {vm.subscription.choices.length > 0 ? (
            <form onSubmit={event => { event.preventDefault(); vm.declare(); }}>
              <label htmlFor="subscription-subject">{label('ui.changes.subscription.subject')}</label>
              <select id="subscription-subject" value={vm.chosen} onChange={event => vm.choose(event.target.value)}>
                {vm.subscription.choices.map(choice => <option key={choice.value} value={choice.value}>{choice.label}</option>)}
              </select>
              <ChangeButton type="submit" className="primary small" disabled={vm.busy}>{label('ui.changes.subscription.declare')}</ChangeButton>
            </form>
          ) : null}
        </section>
      ) : null}
      {vm.scope ? <p className="scope">{vm.scope}</p> : null}
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.comparisons?.map((comparison, index) => (
        <article key={comparison.key} className="comparison">
          <header>
            <h3 id={`changes-comparison-${index}`}>{comparison.versions}</h3>
            <p className={comparison.merged ? 'state merged' : 'state'}>
              <a href={comparison.address} target="_blank" rel="noreferrer">{comparison.stateText}</a>
            </p>
            <p className="compared">{comparison.compared}</p>
          </header>
          {comparison.replay ? (
            <p className="replay">
              <a href={comparison.replay.address} target="_blank" rel="noreferrer">{comparison.replay.opened}</a>
              {' · '}
              <span className={comparison.replay.imported ? 'imported' : 'waiting'}>{comparison.replay.examples}</span>
              {comparison.replay.withdrawn ? <>{' · '}<span className="withdrawn">{comparison.replay.withdrawn}</span></> : null}
            </p>
          ) : null}
          {comparison.proposedApi ? <p className="note proposed-api">{comparison.proposedApi}</p> : null}
          {comparison.leftAside ? <p className="note">{comparison.leftAside}</p> : null}
          {comparison.note ? <p className="note">{comparison.note}</p> : null}
          {comparison.notCompared.length > 0 ? (
            <section className="not-compared" aria-labelledby={`changes-not-compared-${index}`}>
              <h4 id={`changes-not-compared-${index}`}>{label('ui.changes.event.notCompared')}</h4>
              <ul>
                {comparison.notCompared.map(line => <li key={line}>{line}</li>)}
              </ul>
            </section>
          ) : null}
          {comparison.operations.length > 0 ? (
            <table>
              <thead>
                <tr>
                  <th scope="col">{vm.operationHead}</th>
                  <th scope="col">{label('ui.changes.change')}</th>
                  <th scope="col">{label('ui.changes.verdict')}</th>
                  <th scope="col">{label('ui.changes.consumers.column')}</th>
                  {vm.impactHead ? <th scope="col" id={`changes-impact-${index}`}>{vm.impactHead}</th> : null}
                </tr>
              </thead>
              {comparison.operations.map(operation => (
                <tbody key={operation.key}>
                  {operation.rows.map((row, rank) => (
                    <tr key={row.key}>
                      {rank === 0 ? (
                        <th scope="rowgroup" rowSpan={operation.rows.length}>
                          {operation.operation}
                          {operation.path ? <code>{operation.path}</code> : null}
                          {operation.direction ? <p className="direction">{operation.direction}</p> : null}
                          {operation.samples ? <p className="samples">{operation.samples}</p> : null}
                        </th>
                      ) : null}
                      <td className="change">
                        <p className="text">{row.text}</p>
                        {row.effects ? <p className="effects">{row.effects}</p> : null}
                        {row.guide ? (
                          <section className="guide" aria-label={row.guide.title}>
                            <p className="guide-title">{row.guide.title}</p>
                            {row.guide.before ? (
                              <figure aria-label={row.guide.before.title}>
                                <figcaption>{row.guide.before.title}</figcaption>
                                <pre><code>{row.guide.before.code}</code></pre>
                              </figure>
                            ) : null}
                            {row.guide.after ? (
                              <figure aria-label={row.guide.after.title}>
                                <figcaption>{row.guide.after.title}</figcaption>
                                <pre><code>{row.guide.after.code}</code></pre>
                              </figure>
                            ) : null}
                            {row.guide.removed ? <p className="removed">{row.guide.removed}</p> : null}
                            {row.guide.example ? <p className="example">{row.guide.example}</p> : null}
                            <p className="reviewed">
                              {row.guide.reviewed}
                              {row.guide.stale ? <> · <span className="stale">{row.guide.stale}</span></> : null}
                            </p>
                          </section>
                        ) : null}
                        {row.unpublished ? <p className="unpublished">{row.unpublished}</p> : null}
                      </td>
                      <td><span className={`verdict ${row.verdict}`}>{row.label}</span></td>
                      {rank === 0 ? (
                        <td className={operation.seen ? 'consumers' : 'consumers none'} rowSpan={operation.rows.length}>{operation.consumers}</td>
                      ) : null}
                      {rank === 0 && vm.impactHead ? <td className="impact" rowSpan={operation.rows.length}>{operation.impact}</td> : null}
                    </tr>
                  ))}
                </tbody>
              ))}
            </table>
          ) : null}
          {comparison.migration ? (
            <MigrationPanel id={`changes-migration-${index}`} comparisonId={`changes-comparison-${index}`} migration={comparison.migration}
              copied={vm.copied?.key === comparison.key ? vm.copied.which : null} label={label} onCopy={which => vm.copy(comparison, which)} />
          ) : null}
        </article>
      ))}
    </section>
  );
};
