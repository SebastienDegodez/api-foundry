// The search of the « Portail partenaires » (FR-106, FR-602): a field, then what it found, each a link with what it is and the
// API that holds it, or « Aucun résultat pour « methods.delete » ». Every expression is a field of the ViewModel.
import type { PartnerSearchViewModel } from '../usePartnerSearchViewModel/usePartnerSearchViewModel';
import './PartnerSearchView.css';

export type PartnerSearchViewProps = { viewModel: PartnerSearchViewModel };

export const PartnerSearchView = ({ viewModel: vm }: PartnerSearchViewProps) => (
  <div id="partner-search" role="search">
    <label htmlFor="partner-search-text">{vm.label('ui.partnerPortal.search')}</label>
    <input id="partner-search-text" type="search" autoComplete="off" value={vm.text} onChange={event => vm.type(event.target.value)} />
    <p role="status">{vm.status}</p>
    {vm.findings.length === 0 ? null : (
      <ul aria-label={vm.label('ui.partnerPortal.search.results')}>
        {vm.findings.map(finding => (
          <li key={finding.key}>
            <a href={finding.href}>{finding.text}</a>
            <span className="kind">{finding.kind}</span>
            {finding.within ? <span className="within">{finding.within}</span> : null}
          </li>
        ))}
      </ul>
    )}
  </div>
);
