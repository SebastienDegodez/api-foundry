import { useEffect, useState } from 'react';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import type { PartnerPortalAddress } from '../../shared/kernel/foundry';
import { refusalOf, type Refusal } from '../../shared/kernel/labels';
import { portalCompany } from '../../partners/application/partners';

// The portal at the address of the page (FR-603, NFR-07): none when the address names no portal, « #portal/<company> »; else what
// Foundry answers for that company: its sign-in while no one is signed in, the portal once a person of it is, a refusal
// otherwise, the same whether the company exists or not. Asked again when the address names another company. A former address of
// a portal leads to the present one, which the page then shows in its place.
export type PartnerPortal =
  | { kind: 'none' }
  | { kind: 'reading' }
  | { kind: 'entered' }
  | { kind: 'signIn'; portal: PartnerPortalAddress & { signIn: string } }
  | { kind: 'refused'; refusal: Refusal };

type Answered = { api: FoundryApi; company: string; portal: PartnerPortal };

export function usePartnerPortal(api: FoundryApi, wanted: boolean): PartnerPortal {
  const [named, setNamed] = useState(() => portalCompany(window.location.hash));
  useEffect(() => {
    const followed = () => setNamed(portalCompany(window.location.hash));
    window.addEventListener('hashchange', followed);
    return () => window.removeEventListener('hashchange', followed);
  }, []);
  const company = wanted ? named : null;
  const [answered, setAnswered] = useState<Answered | null>(null);
  useEffect(() => {
    if (!company) {
      return;
    }
    let current = true;
    const answer = (portal: PartnerPortal) => current && setAnswered({ api, company, portal });
    api.partnerPortal(company).then(
      ({ signIn, ...portal }) => {
        answer(signIn ? { kind: 'signIn', portal: { ...portal, signIn } } : { kind: 'entered' });
        if (current && portal.address && portal.address !== company) {
          window.history.replaceState(null, '', `#portal/${portal.address}`);
        }
      },
      (error: unknown) => answer({ kind: 'refused', refusal: refusalOf(error) })
    );
    return () => {
      current = false;
    };
  }, [api, company]);
  if (!company) {
    return { kind: 'none' };
  }
  return answered?.api === api && answered.company === company ? answered.portal : { kind: 'reading' };
}
