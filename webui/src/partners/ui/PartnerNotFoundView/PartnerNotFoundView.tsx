import type { Label } from '../../../shared/kernel/labels';
import '../PartnerPortalView/PartnerPortalView.css';

export type PartnerNotFoundViewProps = { label: Label };

// « Page introuvable » at the address of a portal the person has not entered (FR-603, NFR-07), on the same card as the one of an
// API or of an operation that is not open, with « Retour au portail partenaires »: it names no company, whether one exists or not.
export const PartnerNotFoundView = ({ label }: PartnerNotFoundViewProps) => (
  <section id="partner-portal" aria-labelledby="partner-not-found-title">
    <a className="back" href="#partners">{label('ui.partnerPortal.back')}</a>
    <h2 id="partner-not-found-title">{label('ui.partnerPortal.notFound')}</h2>
  </section>
);
