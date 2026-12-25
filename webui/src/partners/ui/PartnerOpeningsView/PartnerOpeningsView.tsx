// The « Partenaires » tab of the page of an API (FR-601, principle 7): « Interne par défaut », each partner company the
// platform declares and whether the API is open to it, for who manages the partners « Ouvrir à Lumen Bank » or
// « Refermer à Lumen Bank », or « Confirmer » and « Écarter » what an import proposed, and the delay of the partner's portal, or these moves disabled with the right missing, then the zone given to it, the mocks of the partners (FR-604), what is masked from every partner
// (FR-602), and the « Journal des décisions ». Every expression is a
// field of the ViewModel.
import type { ReactNode } from 'react';
import type { PartnerOpeningsViewModel } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import { PartnerMasks } from '../PartnerMasks/PartnerMasks';
import './PartnerOpeningsView.css';

export type PartnerOpeningsViewProps = { viewModel: PartnerOpeningsViewModel; children?: ReactNode };

export const PartnerOpeningsView = ({ viewModel: vm, children }: PartnerOpeningsViewProps) => {
  const { label, missingRight } = vm;
  const moves = vm.changeable || missingRight !== null;
  const describedBy = (company: string) => `api-partner-${company}${missingRight ? ' api-partners-missing-right' : ''}`;
  if (!vm.shown) {
    return null;
  }
  return (
    <section id="api-partners" aria-labelledby="api-partners-title">
      <h2 id="api-partners-title" tabIndex={-1} ref={vm.titleNode}>{label('ui.partners.title')}</h2>
      <p className="intro">{label('ui.partners.intro')}</p>
      {vm.rows.length === 0 ? <p className="none">{label('ui.partners.none')}</p> : (
        <table>
          <thead>
            <tr>
              <th scope="col">{label('ui.partners.company')}</th>
              <th scope="col">{label('ui.partners.state')}</th>
              {moves ? <td /> : null}
            </tr>
          </thead>
          <tbody>
            {vm.rows.map(row => (
              <tr key={row.company}>
                <th scope="row" id={`api-partner-${row.company}`}>{row.name}</th>
                <td className={row.open ? 'state open' : 'state'}>{row.state}</td>
                {moves ? (
                  <td>
                    {row.awaiting ? (
                      <span className="answers">
                        <button type="button" className="primary small" disabled={missingRight !== null} aria-disabled={vm.busy}
                          aria-describedby={describedBy(row.company)} onClick={() => vm.answer(row, true)}>{label('ui.partners.confirm')}</button>
                        <button type="button" className="secondary small" disabled={missingRight !== null} aria-disabled={vm.busy}
                          aria-describedby={describedBy(row.company)} onClick={() => vm.answer(row, false)}>{label('ui.partners.dismiss')}</button>
                      </span>
                    ) : (
                      <button type="button" className={row.open ? 'secondary small' : 'primary small'} disabled={vm.busy || missingRight !== null}
                        aria-describedby={missingRight ? 'api-partners-missing-right' : undefined}
                        onClick={() => vm.decide(row.company, !row.open)}>{row.action}</button>
                    )}
                  </td>
                ) : null}
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <output className="answered">{vm.answered}</output>
      {vm.awaiting ? <p className="delay">{label('ui.partners.awaiting')}</p> : null}
      {missingRight ? <p id="api-partners-missing-right" className="missing-right">{missingRight}</p> : null}
      {vm.changeable && vm.rows.length > 0 ? <p className="delay">{label('ui.partners.delay')}</p> : null}
      {children}
      <PartnerMasks viewModel={vm} />
      <h3 id="api-partners-journal">{label('ui.partners.journal')}</h3>
      {vm.journal.length === 0 ? <p className="empty">{label('ui.partners.journal.empty')}</p> : (
        <ul aria-labelledby="api-partners-journal">
          {vm.journal.map(line => <li key={line.key}>{line.text}</li>)}
        </ul>
      )}
    </section>
  );
};
