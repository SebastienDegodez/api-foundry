import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { httpFoundryApi } from '../adapters/httpFoundryApi';
import { bearerToken, type Session } from '../adapters/session';
import type { OpenProposals, TeamSettings } from '../ports/FoundryApi';
import { GenerateScreen } from '../screens/generate/GenerateScreen';
import { NavigationScreen } from '../screens/navigation/NavigationScreen';
import { OverviewScreen } from '../screens/overview/OverviewScreen';
import { ReviewScreen } from '../screens/review/ReviewScreen';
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
// screen shown (the Overview, Generate or the Review) and the proposal under review, which Generate creates.
export const App = ({ base, host, language, session }: AppProps) => {
  const languageNow = useRef(language);
  languageNow.current = language;
  const api = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const speech = useMessages(api, language);
  const standalone = host !== 'microcks';
  // A review link « ?proposal=<id>#<operation item> » (the link of a breaking change in a pull request description)
  // opens that proposal on the Review, with that item selected.
  const linked = useMemo(() => new URLSearchParams(window.location.search).get('proposal') ?? undefined, []);
  const [screen, setScreen] = useState(() => (linked ? 'review' : openingScreen(window.location.hash, standalone)));
  const [focusItem] = useState<string | null>(() => (linked ? decodeURIComponent(window.location.hash.slice(1)) || null : null));
  const [settings, setSettings] = useState<TeamSettings | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The proposal under review: the Review shows it, and its coverage fills zone 7 of the Overview.
  const [proposalId, setProposalId] = useState<string | undefined>(linked);
  // How to send again the generation that created the proposal shown, asking the AI again (E1.7), for the Review.
  const [regeneration, setRegeneration] = useState<Regeneration | null>(null);
  // What waits for a decision in the team space, the figure beside the Review; the proposal's own until it is known.
  const [open, setOpen] = useState<OpenProposals | null>(null);
  const [pending, setPending] = useState<number | null>(null);
  const summarize = useCallback((own: number) => {
    setPending(own);
    api.openProposals().then(setOpen, () => setOpen(null));
  }, [api]);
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
        <NavigationScreen
          labels={speech.labels}
          screen={screen}
          grouped={standalone}
          onScreen={setScreen}
          disabled={{ review: !proposalId }}
          counts={proposalId ? { review: open?.pendingItems ?? pending ?? 0 } : {}}
        />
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
              setScreen('review');
            }}
            onRefusal={setRefusal}
          />
        </div>
        {screen === 'review' && proposalId ? (
          <ReviewScreen
            api={api}
            labels={speech.labels}
            language={speech.language}
            settings={settings}
            proposalId={proposalId}
            focusItem={focusItem}
            regeneration={regeneration}
            onRegenerated={again => {
              setRegeneration(again);
              setProposalId(again.proposalId);
            }}
            onChanged={summarize}
            onRefusal={setRefusal}
          />
        ) : null}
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
