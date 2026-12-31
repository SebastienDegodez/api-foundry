import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { labelOf, refusalText } from '../../shared/kernel/labels';
import { pageNotFound } from '../../partners/application/partners';
import { PartnerNotFoundView } from '../../partners/ui/PartnerNotFoundView/PartnerNotFoundView';
import { PartnerSignInView } from '../../partners/ui/PartnerSignInView/PartnerSignInView';
import { AccountMenu } from '../AccountMenu/AccountMenu';
import { CONTENT } from '../SkipLink/SkipLink';
import { TopBar } from '../TopBar/TopBar';
import { useMessages } from '../useMessages';
import '../PartnerShell/PartnerShell.css';
import type { PartnerPortal } from '../usePartnerPortal/usePartnerPortal';

export type PartnerGateProps = {
  api: FoundryApi;
  language: string;
  portal: Extract<PartnerPortal, { kind: 'signIn' | 'refused' }>;
};

// The page at the address of a portal the person has not entered (FR-603, NFR-07): the sign-in of the company while no one is
// signed in, « Page introuvable » for the address of another company as for one that does not exist, without any name.
export const PartnerGate = ({ api, language, portal }: PartnerGateProps) => {
  const speech = useMessages(api, language);
  const label = (key: string, ...parameters: unknown[]) => labelOf(speech.labels, key, ...parameters);
  const cameBackRefused = new URLSearchParams(window.location.search).has('login_error');
  return (
    <div className="foundry standalone without-navigation portal partner" lang={speech.language}>
      <TopBar standalone label={label} onHome={() => { window.location.hash = '#partners'; }}
        account={<AccountMenu label={label} language={language} />}
        place={<span className="partner-portal"><span className="title">{label('ui.partnerPortal.title')}</span></span>} />
      <main id={CONTENT} tabIndex={-1}>
        {portal.kind === 'signIn' ? <PartnerSignInView label={label} name={portal.portal.name} signIn={portal.portal.signIn} refused={cameBackRefused} /> : null}
        {portal.kind === 'refused' && pageNotFound(portal.refusal) ? <PartnerNotFoundView label={label} /> : null}
        {portal.kind === 'refused' && !pageNotFound(portal.refusal) ? <p className="refusal" role="alert">{refusalText(speech.labels, portal.refusal)}</p> : null}
      </main>
    </div>
  );
};
