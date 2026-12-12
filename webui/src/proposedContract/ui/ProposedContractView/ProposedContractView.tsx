// The page of the proposed contract of an API without contract (EP-001-S15, FR-107, NFR-02): the way back to the catalogue,
// the name of the API marked « proposé · non vérifié », its version, its team and the dated review, a reminder that only
// its shape is shown, then one table per operation: each field, its place, whether it is required and its types. Read
// only; every expression is a row of the ViewModel, and no value of the traffic reaches it.
import type { ProposedContractViewModel } from '../useProposedContractViewModel/useProposedContractViewModel';

export type ProposedContractViewProps = { viewModel: ProposedContractViewModel };

export const ProposedContractView = ({ viewModel: vm }: ProposedContractViewProps) => {
  const { label } = vm;
  return (
    <section id="proposed-contract" aria-labelledby="proposed-contract-title">
      <nav className="crumbs" aria-label={label('ui.proposedContract.title')}>
        <button type="button" className="link" onClick={vm.back}>{label('ui.proposedContract.catalogue')}</button> › {label('ui.proposedContract.title')} › {vm.name}
      </nav>
      <header>
        <h2 id="proposed-contract-title">{vm.name}</h2>
        {vm.facts ? <span className="unverified">{label('ui.proposedContract.unverified')}</span> : null}
      </header>
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.facts ? (
        <>
          <dl className="facts">
            <dt>{label('ui.proposedContract.version')}</dt>
            <dd className="version">{vm.facts.version}</dd>
            <dt>{label('ui.proposedContract.owner')}</dt>
            <dd className="owner">{vm.facts.owner}</dd>
            <dt>{label('ui.proposedContract.review')}</dt>
            <dd className={vm.facts.rejected ? 'review rejected' : 'review'}>{vm.facts.review}</dd>
          </dl>
          <p className="note">{label('ui.proposedContract.note')}</p>
        </>
      ) : null}
      {vm.operations?.map(operation => (
        <article key={operation.key} className="operation">
          <h3>{operation.operation}</h3>
          {operation.fields.length > 0 ? (
            <table>
              <thead>
                <tr>
                  <th scope="col">{label('ui.proposedContract.field')}</th>
                  <th scope="col">{label('ui.proposedContract.place')}</th>
                  <th scope="col">{label('ui.proposedContract.required')}</th>
                  <th scope="col">{label('ui.proposedContract.types')}</th>
                </tr>
              </thead>
              <tbody>
                {operation.fields.map(field => (
                  <tr key={field.key}>
                    <th scope="row">{field.path}</th>
                    <td>{field.place}</td>
                    <td>{field.required}</td>
                    <td className="types">{field.types}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          ) : null}
        </article>
      ))}
    </section>
  );
};
