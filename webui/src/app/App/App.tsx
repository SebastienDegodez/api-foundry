import { useLayoutEffect, useMemo, useRef, useState } from 'react';
import { httpFoundryApi } from '../../shared/infrastructure/httpFoundryApi';
import { bearerToken, type Session } from '../../shared/infrastructure/session';
import { PartnerShell } from '../PartnerShell/PartnerShell';
import { usePartnerCatalogue } from '../usePartnerCatalogue/usePartnerCatalogue';
import { Workspace } from '../Workspace/Workspace';

const ADMINISTRATION = '#admin';

export type AppProps = {
  base: string;
  host: string;
  language: string;
  session?: Session | undefined;
};

// The composition root of the React tree: builds the HTTP adapter, then shows a person of a partner company their portal
// alone (FR-601), and anyone else the workspace.
export const App = ({ base, host, language, session }: AppProps) => {
  // Written during the commit, before any request reads it (handlers send requests too: no useEffectEvent).
  const languageNow = useRef(language);
  useLayoutEffect(() => {
    languageNow.current = language;
  }, [language]);
  const api = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const [administration] = useState(() => window.location.hash === ADMINISTRATION);
  // Standalone, the page waits to know who opened it, so that a partner never sees the workspace nor asks what it reads.
  const audience = usePartnerCatalogue(api, host !== 'microcks' && !administration);
  if (audience.kind === 'reading') {
    return null;
  }
  if (audience.kind === 'partner') {
    return <PartnerShell api={api} language={language} catalogue={audience.catalogue} />;
  }
  return <Workspace api={api} host={host} language={language} session={session} administration={administration} />;
};

