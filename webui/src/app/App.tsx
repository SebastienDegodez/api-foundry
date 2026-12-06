import type { MouseEvent as ReactMouseEvent } from 'react';
import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { saveText, saveWithSession } from '../adapters/download';
import { httpFoundryApi } from '../adapters/httpFoundryApi';
import { bearerToken, type Session } from '../adapters/session';
import type { AuditOverview, FieldDivergenceList, ImportedApi, OpenProposals, TeamSettings } from '../ports/FoundryApi';
import { AdminScreen } from '../screens/admin/AdminScreen';
import { AuditScreen } from '../screens/audit/AuditScreen';
import { ContextScreen } from '../screens/context/ContextScreen';
import { DivergencesScreen } from '../screens/divergences/DivergencesScreen';
import { GenerateScreen } from '../screens/generate/GenerateScreen';
import { NavigationScreen } from '../screens/navigation/NavigationScreen';
import { OnboardingScreen } from '../screens/onboarding/OnboardingScreen';
import { OverviewScreen } from '../screens/overview/OverviewScreen';
import { PreviewScreen } from '../screens/preview/PreviewScreen';
import { ReviewScreen } from '../screens/review/ReviewScreen';
import { SearchScreen } from '../screens/search/SearchScreen';
import { SettingsScreen } from '../screens/settings/SettingsScreen';
import { SourcesScreen } from '../screens/sources/SourcesScreen';
import { WorkflowsScreen } from '../screens/workflows/WorkflowsScreen';
import type { Regeneration } from '../usecases/aiRegeneration';
import { auditCount } from '../usecases/audit';
import { divergenceRows } from '../usecases/divergences';
import { labelOf, refusalOf, refusalText, type Refusal } from '../usecases/labels';
import { HOME, openingScreen } from '../usecases/navigation';
import { showsWithoutMicrocks } from '../usecases/setup';
import lockup from './brand/lockup.svg?raw';
import { useConnections } from './useConnections';
import { useMessages } from './useMessages';
import { useRepositories } from './useRepositories';

const ADMINISTRATION = '#admin';

export type AppProps = {
  base: string;
  host: string;
  language: string;
  session?: Session | undefined;
};

// The composition root of the React tree: builds the HTTP adapter, loads the labels and the team space, holds the
// screen shown (the Overview, Generate, the Review or its Preview, the Workflows, the Contract vs traffic, the Audit, the Sources, the Context, the Settings, the Administration) and the proposal under review, which Generate creates.
export const App = ({ base, host, language, session }: AppProps) => {
  const languageNow = useRef(language);
  languageNow.current = language;
  const api = useMemo(
    () => httpFoundryApi({ base, language: () => languageNow.current, token: () => bearerToken(session, host) }),
    [base, host, session]
  );
  const speech = useMessages(api, language);
  const label = (key: string, ...parameters: unknown[]) => labelOf(speech.labels, key, ...parameters);
  const standalone = host !== 'microcks';
  // A review link « ?proposal=<id>#<operation item> » (the link of a breaking change in a pull request description)
  // opens that proposal on the Review, with that item selected.
  const linked = useMemo(() => new URLSearchParams(window.location.search).get('proposal') ?? undefined, []);
  // « #admin » opens the Administration screen of the AI providers (E4.5) alone: an administrator may belong to no team
  // space, so no navigation is shown and nothing it counts is read.
  const administration = useMemo(() => window.location.hash === ADMINISTRATION, []);
  const [screen, setScreen] = useState(() => (administration ? 'admin' : linked ? 'review' : openingScreen(window.location.hash, standalone)));
  const [focusItem, setFocusItem] = useState<string | null>(() => {
    try {
      return linked ? decodeURIComponent(window.location.hash.slice(1)) || null : null;
    } catch {
      return null;
    }
  });
  const [settings, setSettings] = useState<TeamSettings | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The proposal under review: the Review shows it, and its coverage fills zone 7 of the Overview.
  // « #admin » opens nothing tied to a linked proposal, as in Svelte.
  const [proposalId, setProposalId] = useState<string | undefined>(administration ? undefined : linked);
  // How to send again the generation that created the proposal shown, asking the AI again (E1.7), for the Review.
  const [regeneration, setRegeneration] = useState<Regeneration | null>(null);
  // What waits for a decision in the team space, the figure beside the Review; the proposal's own until it is known.
  const [open, setOpen] = useState<OpenProposals | null>(null);
  const [pending, setPending] = useState<number | null>(null);
  // Where a pull request may be opened, from the Review and from its Preview.
  const team = useRepositories(api, Boolean(proposalId));
  // Standalone: the first launch of the team space and the Connections panel (§19 « Foundry autonome », zone 2).
  const connections = useConnections(api, standalone && !administration);
  // A team space without configuration opens on its first launch (E5.6), unless a review link opened a proposal: as in
  // Svelte, the linked proposal wins.
  const firstLaunch = connections.setup?.firstLaunch === true;
  useEffect(() => {
    if (firstLaunch && !linked) {
      setScreen('onboarding');
    }
  }, [firstLaunch, linked]);
  // An API the search of the top bar found: Generate opens with it chosen.
  const [picked, setPicked] = useState<ImportedApi | null>(null);
  // Only the latest question about what waits in the team space counts: a slow older answer is dropped.
  const asking = useRef(0);
  const refreshOpen = useCallback(() => {
    const mine = ++asking.current;
    api.openProposals().then(
      read => mine === asking.current && setOpen(read),
      () => mine === asking.current && setOpen(null)
    );
  }, [api]);
  // The audits of the team space, the figure beside the Audit entry: read once, then as the Audit screen reads them; only
  // the latest reading counts, so a slow first answer never overwrites what the screen showed since.
  const [audits, setAudits] = useState<AuditOverview | null>(null);
  const auditing = useRef(0);
  const audited = useCallback((read: AuditOverview) => {
    auditing.current++;
    setAudits(read);
  }, []);
  useEffect(() => {
    if (administration) {
      return;
    }
    const mine = ++auditing.current;
    api.auditOverview().then(
      read => mine === auditing.current && setAudits(read),
      () => mine === auditing.current && setAudits(null)
    );
    return () => {
      auditing.current++;
    };
  }, [api, administration]);
  // The divergences of the contracts, the figure beside the Contract vs traffic entry standalone (the navigation grouped): read
  // once, and again once a first launch is recorded; only the latest reading counts, and none is read inside a host page,
  // which shows a row of tabs without figures.
  const [divergences, setDivergences] = useState<FieldDivergenceList | null>(null);
  useEffect(() => {
    if (!standalone || administration) {
      return;
    }
    let current = true;
    api.fieldDivergences().then(
      read => current && setDivergences(read),
      () => current && setDivergences(null)
    );
    return () => {
      current = false;
    };
  }, [api, standalone, administration, connections.round]);
  const summarize = useCallback((own: number) => {
    setPending(own);
    refreshOpen();
  }, [refreshOpen]);
  useEffect(() => {
    if (!administration) {
      refreshOpen();
    }
    return () => {
      asking.current++;
    };
  }, [refreshOpen, administration]);
  // A refusal belongs to the calls it answered: a new API or proposal starts without it.
  useEffect(() => setRefusal(null), [api, proposalId]);
  // Why a proposal could not be read: it stays visible on the screen the person came back to, until another proposal is
  // opened.
  const [unreadable, setUnreadable] = useState<Refusal | null>(null);
  useEffect(() => setUnreadable(null), [api]);
  // Inside a host page, a download link fetches its file with the host's session instead of leaving the page (E5.6).
  const download = (event: ReactMouseEvent<HTMLElement>) => {
    const link = (event.target as Element).closest?.('a[data-download]') as HTMLAnchorElement | null;
    if (!link || (host !== 'microcks' && !session)) {
      return;
    }
    event.preventDefault();
    bearerToken(session, host)
      .then(token => saveWithSession(link.href, token))
      .catch((error: unknown) => setRefusal(refusalOf(error)));
  };
  useEffect(() => {
    let current = true;
    api.teamSpace().then(
      read => current && setSettings(read),
      // An administrator may belong to no team space: « #admin » leaves that refusal out, as in Svelte.
      (error: unknown) => current && !administration && setRefusal(refusalOf(error))
    );
    return () => {
      current = false;
    };
  }, [api, administration]);

  return (
    <div className={`foundry${standalone ? ' standalone' : ''}`} lang={speech.language} onClick={download}>
      <header className="top-bar">
        {standalone ? (
          // The API Foundry lockup (DESIGN.md): the marine parts follow the ink colour, the orange stays.
          <h1 className="brand logo" dangerouslySetInnerHTML={{ __html: lockup }} />
        ) : (
          <h1 className="brand">API Foundry</h1>
        )}
        <span className="space-label">{label('ui.overview.space')}</span>
        <span id="space" className="space">{settings?.teamSpace ?? '—'}</span>
        {standalone && screen !== 'onboarding' && !administration ? (
          <SearchScreen api={api} labels={speech.labels} page={document} disabled={{ review: !proposalId }} onScreen={setScreen}
            onApi={found => {
              setPicked({ ...found });
              setScreen('generate');
            }} />
        ) : null}
      </header>
      <p id="team-space" className="team-space" role="status">
        {settings ? label('ui.teamSpace.settings', settings.teamSpace, settings.seed ?? '—', label(`ui.examplesMode.${settings.examples}`)) : null}
      </p>
      {administration || screen === 'onboarding' ? null : (
        <div className="sidebar">
          <NavigationScreen
            labels={speech.labels}
            screen={screen}
            grouped={standalone}
            onScreen={setScreen}
            disabled={{ review: !proposalId }}
            links={connections.links}
            onConnect={() => setScreen('onboarding')}
            counts={{
              ...(proposalId || open ? { review: open?.pendingItems ?? pending ?? 0 } : {}),
              ...(audits?.contracts.length ? { audit: auditCount(audits) } : {}),
              ...(divergenceRows(divergences).length ? { divergences: divergenceRows(divergences).length } : {})
            }}
          />
        </div>
      )}
      <main>
        {showsWithoutMicrocks(connections.setup, screen) ? (
          <p id="without-microcks" className="banner" role="status">
            <strong>{label('ui.banner.withoutMicrocks.title')}</strong>
            <span>{label('ui.banner.withoutMicrocks.text')}</span>
            <a href="#connect-microcks" onClick={event => { event.preventDefault(); setScreen('onboarding'); }}>
              {label('ui.banner.withoutMicrocks.connect')}</a>
          </p>
        ) : null}
        {screen === 'onboarding' ? (
          <OnboardingScreen api={api} labels={speech.labels} setup={connections.setup}
            onFinished={recorded => {
              connections.recorded(recorded);
              setScreen(HOME);
              api.teamSpace().then(setSettings, (error: unknown) => setRefusal(refusalOf(error)));
            }}
            onSkip={() => setScreen(HOME)} onRefusal={setRefusal} />
        ) : null}
        <div hidden={screen !== 'generate'}>
          <GenerateScreen
            api={api}
            labels={speech.labels}
            settings={settings}
            picked={picked}
            onGenerated={(proposal, regeneration) => {
              setRegeneration(regeneration);
              setUnreadable(null);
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
              setFocusItem(null);
              setProposalId(again.proposalId);
            }}
            onOpened={opened => {
              setRegeneration(null);
              setFocusItem(null);
              setProposalId(opened);
            }}
            onUnavailable={why => {
              setUnreadable(why);
              setProposalId(undefined);
              setScreen(HOME);
            }}
            onChanged={summarize}
            onRefusal={setRefusal}
            repositories={team.repositories}
            repositoriesRefused={team.refused}
            onPreview={() => setScreen('preview')}
          />
        ) : null}
        {screen === 'preview' && proposalId ? (
          <PreviewScreen
            api={api}
            labels={speech.labels}
            proposalId={proposalId}
            repositories={team.repositories}
            repositoriesRefused={team.refused}
            onBack={() => setScreen('review')}
            onChanged={summarize}
            onRefusal={setRefusal}
          />
        ) : null}
        {screen === 'workflows' ? (
          <WorkflowsScreen
            api={api}
            labels={speech.labels}
            saveFile={saveText}
            onOpened={opened => {
              // The new examples of an Arazzo, opened as a proposal: it has no generation to send again.
              setRegeneration(null);
              setUnreadable(null);
              setFocusItem(null);
              setProposalId(opened.proposalId);
              setScreen('review');
            }}
            onRefusal={setRefusal}
          />
        ) : null}
        {screen === 'divergences' ? (
          <DivergencesScreen api={api} saveFile={saveText} labels={speech.labels} onRefusal={setRefusal} />
        ) : null}
        {screen === 'audit' ? <AuditScreen api={api} saveFile={saveText} labels={speech.labels} onAudited={audited} onRefusal={setRefusal} /> : null}
        {screen === 'sources' ? (
          <SourcesScreen
            api={api}
            labels={speech.labels}
            onOpened={opened => {
              // The candidates opened as a proposal: it has no generation to send again.
              setRegeneration(null);
              setUnreadable(null);
              setFocusItem(null);
              setProposalId(opened.proposalId);
              setScreen('review');
            }}
            onRefusal={setRefusal}
          />
        ) : null}
        {screen === 'context' ? (
          <ContextScreen api={api} labels={speech.labels} onRefusal={setRefusal} onAdministration={() => setScreen('admin')} />
        ) : null}
        {screen === 'admin' ? (
          <AdminScreen
            api={api}
            labels={speech.labels}
            language={speech.language}
            teamSpace={settings?.teamSpace}
            onBack={() => setScreen('context')}
            onRefusal={setRefusal}
          />
        ) : null}
        {screen === 'settings' ? (
          <SettingsScreen api={api} labels={speech.labels} teamSpace={settings?.teamSpace} onRefusal={setRefusal} />
        ) : null}
        {screen === HOME ? <p className="tagline">{label('ui.overview.tagline')}</p> : null}
        {screen === HOME ? (
          <OverviewScreen
            api={api}
            labels={speech.labels}
            language={speech.language}
            proposalId={proposalId}
            onRefusal={setRefusal}
          />
        ) : null}
        <p id="refusal" className="refusal" role="alert">{refusalText(speech.labels, refusal ?? unreadable ?? speech.refusal)}</p>
      </main>
    </div>
  );
};
