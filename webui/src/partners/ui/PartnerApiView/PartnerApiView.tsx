// The page of one API of the « Portail partenaires » (FR-601, FR-607): its name, « version 2.3.0 » and « vérifiée le
// 2026-12-10 », what its contract says of it, its breaking changes behind a link,
// and its operations, each a link to its page with its key and its group;
// « Page introuvable » for an API not open as for one that exists nowhere; « Retour au portail partenaires ». Every
// expression is a field of the ViewModel.
import type { PartnerApiViewModel } from '../usePartnerApiViewModel/usePartnerApiViewModel';
import '../PartnerPortalView/PartnerPortalView.css';

export type PartnerApiViewProps = { viewModel: PartnerApiViewModel };

export const PartnerApiView = ({ viewModel: vm }: PartnerApiViewProps) => {
  if (!vm.line && !vm.notFound) {
    return null;
  }
  return (
    <section id="partner-portal" aria-labelledby="partner-api-title">
      <a className="back" href={vm.back}>{vm.label('ui.partnerPortal.back')}</a>
      {vm.line ? (
        <>
          <h2 id="partner-api-title">{vm.line.name}</h2>
          <p className="facts">
            <span className="version">{vm.line.version}</span>
            <span className="verified">{vm.line.verified}</span>
          </p>
          {vm.description ? <p className="description">{vm.description}</p> : null}
          <p className="facts">
            <a href={vm.changes}>{vm.label('ui.partnerPortal.changes')}</a>
            <a href={vm.tools}>{vm.label('ui.partnerPortal.tools')}</a>
          </p>
          <h3 id="partner-operations-title">{vm.label('ui.partnerPortal.operations')}</h3>
          {vm.operations.length === 0 ? <p className="empty">{vm.label('ui.partnerPortal.operations.none')}</p> : (
            <ul aria-labelledby="partner-operations-title">
              {vm.operations.map(operation => (
                <li key={operation.href}>
                  <a href={operation.href}>{operation.name}</a>
                  <code className="key">{operation.key}</code>
                  {operation.group ? <span className="group">{operation.group}</span> : null}
                </li>
              ))}
            </ul>
          )}
        </>
      ) : <h2 id="partner-api-title">{vm.label('ui.partnerPortal.notFound')}</h2>}
    </section>
  );
};
