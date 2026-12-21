// The « Portail partenaires » (FR-601, principle 7): « Vous voyez seulement les API ouvertes à Lumen Bank. », then each API
// open to the company, its name as a link to its page, « version 2.3.0 » and « vérifiée le 2026-12-10 ». Every expression
// is a field of the ViewModel.
import type { PartnerPortalViewModel } from '../usePartnerPortalViewModel/usePartnerPortalViewModel';
import './PartnerPortalView.css';

export type PartnerPortalViewProps = { viewModel: PartnerPortalViewModel };

export const PartnerPortalView = ({ viewModel: vm }: PartnerPortalViewProps) => (
  <section id="partner-portal" aria-labelledby="partner-portal-title">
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
