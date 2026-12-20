// The page of one API of the « Portail partenaires » (FR-601): its name, « version 2.3.0 » and « vérifiée le 2026-12-10 »;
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
        </>
      ) : <h2 id="partner-api-title">{vm.label('ui.partnerPortal.notFound')}</h2>}
    </section>
  );
};
