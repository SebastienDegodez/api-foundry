import { useLayoutEffect, useMemo, useRef, useState } from 'react';
import { httpFoundryApi } from '../../shared/infrastructure/httpFoundryApi';
import { ReadOnlyReason } from '../../shared/ChangeButton/ChangeButton';
import { GivenApis } from '../../shared/OfOneApi/OfOneApi';
import { bearerToken, type Session } from '../../shared/infrastructure/session';
import { ConnectAgentPage } from '../ConnectAgentPage/ConnectAgentPage';
import { PartnerGate } from '../PartnerGate/PartnerGate';
import { PartnerShell } from '../PartnerShell/PartnerShell';
import { READER_NOTICE } from '../ReaderNotice/ReaderNotice';
import { usePartnerCatalogue } from '../usePartnerCatalogue/usePartnerCatalogue';
import { usePartnerPortal } from '../usePartnerPortal/usePartnerPortal';
import { useWorkingSpace } from '../useWorkingSpace/useWorkingSpace';
import { Workspace } from '../Workspace/Workspace';

const ADMINISTRATION = ['#admin', '#rights'];
const CONNECT_AGENT = '#connect-agent';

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
  const person = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const [administration] = useState(() => ADMINISTRATION.includes(window.location.hash));
  const [connectsAnAgent] = useState(() => host !== 'microcks' && window.location.hash === CONNECT_AGENT);
  const portal = usePartnerPortal(person, host !== 'microcks' && !administration);
  const atTheGate = portal.kind !== 'none' && portal.kind !== 'entered';
  // Standalone, the page waits to know who opened it, so that a partner never sees the workspace nor asks what it reads.
  const audience = usePartnerCatalogue(person, host !== 'microcks' && !administration && !atTheGate);
  // The team space they work in, named in every request of the workspace, even their only one: a role given meanwhile in a
  // second space does not stop the page (§11 Isolation).
  const space = useWorkingSpace(person, !atTheGate && audience.kind === 'internal' && !connectsAnAgent);
  const teamSpace = space.chosen;
  // The screen open when the person chose another team: the workspace of that team opens on it.
  const [kept, setKept] = useState<string | undefined>();
  const api = useMemo(
    () => (teamSpace ? httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host), teamSpace }) : person),
    [base, host, session, teamSpace, person]
  );
  if (portal.kind === 'signIn' || portal.kind === 'refused') {
    return <PartnerGate api={person} language={language} portal={portal} />;
  }
  if (portal.kind === 'reading' || audience.kind === 'reading') {
    return null;
  }
  if (audience.kind === 'partner') {
    return <PartnerShell api={person} language={language} catalogue={audience.catalogue} />;
  }
  if (connectsAnAgent) {
    return <ConnectAgentPage api={person} language={language} />;
  }
  if (space.reading) {
    return null;
  }
  return (
    <ReadOnlyReason value={space.readOnly ? READER_NOTICE : null}>
      <GivenApis value={space.givenApis}>
        <Workspace key={teamSpace} api={api} host={host} language={language} session={session} administration={administration} space={space} kept={kept} onLeave={setKept} />
      </GivenApis>
    </ReadOnlyReason>
  );
};

