import { useEffect, useMemo, useRef, useState } from 'react';
import { httpFoundryApi } from '../adapters/httpFoundryApi';
import { bearerToken, type Session } from '../adapters/session';
import type { TeamSettings } from '../ports/FoundryApi';
import { GenerateScreen } from '../screens/generate/GenerateScreen';
import { NavigationScreen } from '../screens/navigation/NavigationScreen';
import { OverviewScreen } from '../screens/overview/OverviewScreen';
import type { Regeneration } from '../usecases/aiRegeneration';
import { refusalOf, refusalText, type Refusal } from '../usecases/labels';
import { HOME, openingScreen } from '../usecases/navigation';
import { useMessages } from './useMessages';

export type AppProps = {
  base: string;
  host: string;
  language: string;
  session?: Session | undefined;
};

// The composition root of the React tree: builds the HTTP adapter, loads the labels and the team space, holds the
// screen shown (the Overview or Generate for now) and what Generate created.
export const App = ({ base, host, language, session }: AppProps) => {
  const languageNow = useRef(language);
  languageNow.current = language;
  const api = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const speech = useMessages(api, language);
  const standalone = host !== 'microcks';
  const [screen, setScreen] = useState(() => openingScreen(window.location.hash, standalone));
  const [settings, setSettings] = useState<TeamSettings | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // A review link « ?proposal=<id> » opens that proposal: its coverage fills zone 7 of the Overview. A proposal
  // Generate created opens the same way, until the Review screen is ported.
  const [proposalId, setProposalId] = useState<string | undefined>(
    () => new URLSearchParams(window.location.search).get('proposal') ?? undefined
  );
  // How to send again the generation that created the proposal shown, asking the AI again (E1.7), for the Review.
  const [, setRegeneration] = useState<Regeneration | null>(null);
  // A refusal belongs to the calls it answered: a new API or proposal starts without it.
  useEffect(() => setRefusal(null), [api, proposalId]);
  useEffect(() => {
    let current = true;
    api.teamSpace().then(
      read => current && setSettings(read),
      (error: unknown) => current && setRefusal(refusalOf(error))
    );
    return () => {
      current = false;
    };
  }, [api]);

  return (
    <div className={`foundry${standalone ? ' standalone' : ''}`} lang={speech.language}>
      <header className="top-bar">
        <h1 className="brand">API Foundry</h1>
      </header>
      <div className="sidebar">
        <NavigationScreen labels={speech.labels} screen={screen} grouped={standalone} onScreen={setScreen} />
      </div>
      <main>
        <div hidden={screen !== 'generate'}>
          <GenerateScreen
            api={api}
            labels={speech.labels}
            settings={settings}
            onGenerated={(proposal, regeneration) => {
              setRegeneration(regeneration);
              setProposalId(proposal.proposalId);
              setScreen(HOME);
            }}
            onRefusal={setRefusal}
          />
        </div>
        {screen === HOME ? (
          <OverviewScreen
            api={api}
            labels={speech.labels}
            language={speech.language}
            proposalId={proposalId}
            onRefusal={setRefusal}
          />
        ) : null}
        <p id="refusal" className="refusal" role="alert">{refusalText(speech.labels, refusal ?? speech.refusal)}</p>
      </main>
    </div>
  );
};
