import { useEffect, useState } from 'react';
import type { PartnerCatalogue } from '../../shared/kernel/foundry';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { labelOf, refusalText, type Refusal } from '../../shared/kernel/labels';
import { openedPage } from '../../partners/application/partners';
import { PartnerPortalScreen } from '../../partners/ui/PartnerPortalScreen/PartnerPortalScreen';
import { AccountMenu } from '../AccountMenu/AccountMenu';
import { CONTENT } from '../SkipLink/SkipLink';
import { TopBar } from '../TopBar/TopBar';
import { useMessages } from '../useMessages';
import './PartnerShell.css';

export type PartnerShellProps = {
  api: FoundryApi;
  language: string;
  catalogue: PartnerCatalogue;
};

// The page of a person of a partner company (FR-601, principle 7): the top bar names the « Portail partenaires » and their
// company, and the page shows the APIs open to it, or one of them at « #partners/<name> »,
// its breaking changes at « #partner-changes/<name> » and one of its operations at « #partners/<name>/<operation> ». No
// navigation, no search, no team space: nothing of the workspace nor of the internal portal.
export const PartnerShell = ({ api, language, catalogue }: PartnerShellProps) => {
  const speech = useMessages(api, language);
  const label = (key: string, ...parameters: unknown[]) => labelOf(speech.labels, key, ...parameters);
  const [hash, setHash] = useState(() => window.location.hash);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  useEffect(() => {
    const followed = () => setHash(window.location.hash);
    window.addEventListener('hashchange', followed);
    return () => window.removeEventListener('hashchange', followed);
  }, []);
  return (
    <div className="foundry standalone without-navigation portal partner" lang={speech.language}>
      <TopBar standalone label={label} onHome={() => { window.location.hash = '#partners'; }}
        account={<AccountMenu label={label} language={language} />}
        place={(
          <span className="partner-portal">
            <span className="title">{label('ui.partnerPortal.title')}</span>
            <span className="badge">{label('ui.partnerPortal.badge', catalogue.name)}</span>
            {catalogue.administrator ? <span className="role">{label('ui.partnerPortal.role.administrator')}</span> : null}
          </span>
        )} />
      <main id={CONTENT} tabIndex={-1}>
        <PartnerPortalScreen api={api} catalogue={catalogue} labels={speech.labels} opened={openedPage(hash)} onRefusal={setRefusal} />
        <p id="refusal" className="refusal" role="alert">{refusalText(speech.labels, refusal ?? speech.refusal)}</p>
      </main>
    </div>
  );
};
