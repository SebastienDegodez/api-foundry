import { useLayoutEffect, useMemo, useRef, useState } from 'react';
import { httpFoundryApi } from '../../shared/infrastructure/httpFoundryApi';
import { bearerToken, type Session } from '../../shared/infrastructure/session';
import { PartnerGate } from '../PartnerGate/PartnerGate';
import { PartnerShell } from '../PartnerShell/PartnerShell';
import { usePartnerCatalogue } from '../usePartnerCatalogue/usePartnerCatalogue';
import { usePartnerPortal } from '../usePartnerPortal/usePartnerPortal';
import { Workspace } from '../Workspace/Workspace';

const ADMINISTRATION = ['#admin', '#rights'];

export type AppProps = {
  base: string;
  host: string;
  language: string;
  session?: Session | undefined;
};

// The composition root of the React tree: builds the HTTP adapter, then shows a person of a partner company their portal
// alone (FR-601), and anyone else the workspace. The address of a portal, « #portal/<company> », first asks who may enter it
// (FR-603): its sign-in or « Page introuvable » in place of any other page.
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
  const [administration] = useState(() => ADMINISTRATION.includes(window.location.hash));
  const portal = usePartnerPortal(api, host !== 'microcks' && !administration);
  const atTheGate = portal.kind !== 'none' && portal.kind !== 'entered';
  // Standalone, the page waits to know who opened it, so that a partner never sees the workspace nor asks what it reads.
  const audience = usePartnerCatalogue(api, host !== 'microcks' && !administration && !atTheGate);
  if (portal.kind === 'signIn' || portal.kind === 'refused') {
    return <PartnerGate api={api} language={language} portal={portal} />;
  }
  if (portal.kind === 'reading' || audience.kind === 'reading') {
    return null;
  }
  if (audience.kind === 'partner') {
    return <PartnerShell api={api} language={language} catalogue={audience.catalogue} />;
  }
  return <Workspace api={api} host={host} language={language} session={session} administration={administration} />;
};

