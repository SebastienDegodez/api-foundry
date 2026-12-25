// The « Changements » page of an API of the « Portail partenaires » (FR-609, FR-607): version by version, « v2.3.0 → v3.0.0 (proposée) » and
// « v2.3.0 servie jusqu'au 2027-03-31 » once announced, then each breaking change, « reason devient obligatoire dans
// refunds.create », with its migration guide, its calls before and after, « relu par l'équipe propriétaire le 2026-12-15 »;
// « Page introuvable » for an API not open as for one that exists nowhere. Every expression is a field of the ViewModel.
import { PartnerCallFigure } from '../PartnerCallFigure/PartnerCallFigure';
import type { PartnerChangesViewModel } from '../usePartnerChangesViewModel/usePartnerChangesViewModel';
import '../PartnerPortalView/PartnerPortalView.css';
import './PartnerChangesView.css';

export type PartnerChangesViewProps = { viewModel: PartnerChangesViewModel };

export const PartnerChangesView = ({ viewModel: vm }: PartnerChangesViewProps) => {
  if (vm.name === null && !vm.notFound) {
    return null;
  }
  return (
    <section id="partner-portal" aria-labelledby="partner-changes-title">
      <a className="back" href={vm.back.href}>{vm.back.text}</a>
      {vm.name === null ? <h2 id="partner-changes-title">{vm.label('ui.partnerPortal.notFound')}</h2> : (
        <>
          <h2 id="partner-changes-title">{vm.name} · {vm.label('ui.partnerPortal.changes')}</h2>
          {vm.empty ? <p className="empty">{vm.empty}</p> : null}
          {vm.versions.map(version => (
            <section key={version.key} className="release" aria-label={version.title}>
              <h3>{version.title}</h3>
              {version.served ? <p className="served">{version.served}</p> : null}
              {version.changes.map(change => (
                <article key={change.key} aria-label={change.text}>
                  <h4>{change.text}</h4>
                  {change.explanation ? <p>{change.explanation}</p> : null}
                  {change.before ? <PartnerCallFigure call={change.before} /> : null}
                  {change.after ? <PartnerCallFigure call={change.after} /> : null}
                  {change.noCall ? <p className="none">{change.noCall}</p> : null}
                  {change.removed ? <p className="removed">{change.removed}</p> : null}
                  <p className="reviewed">{change.reviewed}</p>
                </article>
              ))}
            </section>
          ))}
        </>
      )}
    </section>
  );
};
