// The « Portail partenaires » (FR-601, principle 7): the notices of the breaking changes of the APIs open to the
// company (FR-609), when there are some; « Vous voyez seulement les API ouvertes à Lumen Bank. », then each API
// open to the company, its name as a link to its page, « version 2.3.0 » and « vérifiée le 2026-12-10 ». Every expression
// is a field of the ViewModel.
import type { PartnerPortalViewModel } from '../usePartnerPortalViewModel/usePartnerPortalViewModel';
import './PartnerPortalView.css';

export type PartnerPortalViewProps = { viewModel: PartnerPortalViewModel };

export const PartnerPortalView = ({ viewModel: vm }: PartnerPortalViewProps) => (
  <section id="partner-portal" aria-labelledby="partner-portal-title">
    {vm.notices.length === 0 ? null : (
      <>
        <h2 id="partner-notices-title">{vm.label('ui.partnerPortal.notices')}</h2>
        <ul className="notices" aria-labelledby="partner-notices-title">
          {vm.notices.map(notice => <li key={notice.text}><a href={notice.href}>{notice.text}</a></li>)}
        </ul>
      </>
    )}
    <h2 id="partner-portal-title">{vm.heading}</h2>
    <p className="intro">{vm.intro}</p>
    {vm.empty ? <p className="empty">{vm.empty}</p> : (
      <ul aria-labelledby="partner-portal-title">
        {vm.apis.map(api => (
          <li key={api.name}>
            <a href={api.href}>{api.name}</a>
            <span className="version">{api.version}</span>
            <span className="verified">{api.verified}</span>
          </li>
        ))}
      </ul>
    )}
  </section>
);
