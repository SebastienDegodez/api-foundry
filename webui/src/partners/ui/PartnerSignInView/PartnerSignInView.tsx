import type { Label } from '../../../shared/kernel/labels';
import './PartnerSignInView.css';

export type PartnerSignInViewProps = {
  label: Label;
  // « Lumen Bank », and the address that sends the person to its identity provider.
  name: string;
  signIn: string;
  // Whether the person comes back from a sign-in that did not complete.
  refused: boolean;
};

// The page at the address of a partner company's portal while no one is signed in (FR-603): « Se connecter avec Lumen Bank »,
// at the identity provider of the company, without any account or password in Foundry.
export const PartnerSignInView = ({ label, name, signIn, refused }: PartnerSignInViewProps) => (
  <section id="partner-sign-in" aria-labelledby="partner-sign-in-title">
    <h2 id="partner-sign-in-title">{name}</h2>
    <p>{label('ui.partnerPortal.signIn.intro', name)}</p>
    {refused ? <p className="refused" role="alert">{label('ui.partnerPortal.signIn.refused', name)}</p> : null}
    <a className="primary" href={signIn}>{label('ui.partnerPortal.signIn', name)}</a>
  </section>
);
