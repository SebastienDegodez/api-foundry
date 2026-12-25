// « Mocks des partenaires » (FR-604): how the mock of each partner company stands, one line each. Nothing to press: Foundry and
// the sandbox repository do it all. Every expression is a field of the ViewModel.
import type { PartnerMocksViewModel } from '../usePartnerMocksViewModel/usePartnerMocksViewModel';
import './PartnerMocks.css';

export type PartnerMocksProps = { viewModel: PartnerMocksViewModel };

export const PartnerMocks = ({ viewModel: { label, shown, lines, unread } }: PartnerMocksProps) => shown ? (
  <section id="api-partner-mocks" aria-labelledby="api-partner-mocks-title">
    <h3 id="api-partner-mocks-title">{label('ui.partners.mocks')}</h3>
    <p className="intro">{label('ui.partners.mocks.intro')}</p>
    {unread ? <p className="unread" role="status">{unread}</p> : null}
    {lines.length === 0 ? <p className="none">{label('ui.partners.mocks.none')}</p> : (
      <ul aria-labelledby="api-partner-mocks-title">
        {lines.map(line => <li key={line.key} className={line.imported ? 'imported' : undefined}>{line.text}</li>)}
      </ul>
    )}
  </section>
) : null;
