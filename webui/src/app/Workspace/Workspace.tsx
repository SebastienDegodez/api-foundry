import { useCallback, useEffect, useState } from 'react';
import { saveText } from '../../shared/infrastructure/download';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import type { Session } from '../../shared/infrastructure/session';
import { AdminScreen } from '../../admin/ui/AdminScreen';
import { AgentLinkScreen } from '../../agents/ui/AgentLinkScreen/AgentLinkScreen';
import { AgentsScreen } from '../../agents/ui/AgentsScreen/AgentsScreen';
import { CliScreen } from '../../cli/ui/CliScreen/CliScreen';
import { ContextScreen } from '../../context/ui/ContextScreen';
import { GenerateScreen } from '../../generate/ui/GenerateScreen';
import { JoinScreen } from '../../joining/ui/JoinScreen/JoinScreen';
import { NavigationScreen } from '../../navigation/ui/NavigationScreen';
import { OnboardingScreen } from '../../onboarding/ui/OnboardingScreen';
import { OverviewScreen } from '../../overview/ui/OverviewScreen';
import { PreviewScreen } from '../../preview/ui/PreviewScreen';
import { ReviewScreen } from '../../review/ui/ReviewScreen';
import { RightsScreen } from '../../rights/ui/RightsScreen/RightsScreen';
import { SearchScreen } from '../../search/ui/SearchScreen';
import { SettingsScreen } from '../../settings/ui/SettingsScreen';
import { TutorialLauncherScreen } from '../../tutorial/ui/TutorialLauncherScreen/TutorialLauncherScreen';
import { TutorialScreen } from '../../tutorial/ui/TutorialScreen/TutorialScreen';
import { MyAgentsScreen } from '../../myAgents/ui/MyAgentsScreen/MyAgentsScreen';
import { TokensScreen } from '../../tokens/ui/TokensScreen/TokensScreen';
import { SourcesScreen } from '../../sources/ui/SourcesScreen';
import { WorkflowsScreen } from '../../workflows/ui/WorkflowsScreen';
import { useAgentFindings } from '../../contractScore/ui/useAgentFindings/useAgentFindings';
import { useDivergences } from '../../divergences/ui/useDivergences';
import { useOnChange } from '../../shared/useOnChange/useOnChange';
import type { Regeneration } from '../../shared/application/aiRegeneration';
import { labelOf, refusalText, type Refusal } from '../../shared/kernel/labels';
import { cataloguePage, companyEntries, HOME, hostEntries, keptScreen, LANDING, linkedChanges, linkedScreen, menuEntries, openingScreen, portalPage, screenTabs, SCREENS } from '../../shared/application/navigation';
import { spaceText } from '../../shared/kernel/spaces';
import { clamped, holderOf, reachable, tourOf } from '../../tutorial/application/tutorial';
import { showsWithoutMicrocks } from '../../onboarding/application/setup';
import { AccountMenu } from '../AccountMenu/AccountMenu';
import { CatalogueWithChanges } from '../CatalogueWithChanges/CatalogueWithChanges';
import { CompanyNavigation } from '../CompanyNavigation/CompanyNavigation';
import { MenuDialog } from '../MenuDialog/MenuDialog';
import { NoSpaceNotice } from '../NoSpaceNotice/NoSpaceNotice';
import { QualityScreen } from '../QualityScreen/QualityScreen';
import { ReaderNotice } from '../ReaderNotice/ReaderNotice';
import { ScreenTabs } from '../ScreenTabs/ScreenTabs';
import { CONTENT } from '../SkipLink/SkipLink';
import { TeamPicker } from '../TeamPicker/TeamPicker';
import { TeamSpaceLine } from '../TeamSpaceLine/TeamSpaceLine';
import { TopBar } from '../TopBar/TopBar';
import { useAudits } from '../useAudits';
import { useConnections } from '../useConnections';
import { useDownloadLinks } from '../useDownloadLinks';
import { useMessages } from '../useMessages';
import { useOpenProposals } from '../useOpenProposals';
import { useNarrow } from '../useNarrow/useNarrow';
import { useRepositories } from '../useRepositories';
import { useTeamSpace } from '../useTeamSpace';
import type { WorkingSpace } from '../useWorkingSpace/useWorkingSpace';
import { waitingFindings } from '../waitingFindings/waitingFindings';
import { WithoutMicrocksBanner } from '../WithoutMicrocksBanner/WithoutMicrocksBanner';

// The screens about the instance or the person, not about the team space they work in: a reader of it is told nothing there.
const BEYOND_THE_SPACE = new Set(['admin', 'rights', 'my-agents', 'tokens', 'join']);
// Every other screen, but the pages of the portal and the Overview, which leads to « Rejoindre un espace », waits for a team space.
const NEEDS_A_SPACE = Object.fromEntries(SCREENS.filter(screen => screen !== HOME && !BEYOND_THE_SPACE.has(screen) && !portalPage(screen)).map(screen => [screen, true]));

export type WorkspaceProps = {
  api: FoundryApi;
  host: string;
  language: string;
  session?: Session | undefined;
  // « #admin » (the AI providers, E4.5) or « #rights » (the roles of a team space, A2.2): that Administration screen alone.
  administration: boolean;
  // The team spaces of the person and the one they work in (A2.2): another one opens a new workspace.
  space: WorkingSpace;
  // The screen that was open when the person came from another team space; none at first.
  kept?: string | undefined;
  onLeave: (screen: string) => void;
};

// The workspace of a person of the company: loads the labels and the team space, holds the screen shown (the catalogue,
// the page for agents, the one of the command line, the Overview, Generate, the Review or its Preview, the Workflows, « Quality »,
// the Sources, the Context, the Settings, the Administration) and the proposal under review, which Generate creates.
export const Workspace = ({ api, host, language, session, administration, space, kept, onLeave }: WorkspaceProps) => {
  const speech = useMessages(api, language);
  const label = (key: string, ...parameters: unknown[]) => labelOf(speech.labels, key, ...parameters);
  const standalone = host !== 'microcks';
  // A review link « ?proposal=<id>#<operation item> » (the link of a breaking change in a pull request description)
  // opens that proposal on the Review, with that item selected.
  const [linked] = useState(() => new URLSearchParams(window.location.search).get('proposal') ?? undefined);
  // « #changes/<API> », the link of a migration guide in the changelog of an SDK (EP-007), opens the « Changements » page of that API.
  const [linkedApi] = useState(() => (administration || linked || kept ? null : linkedChanges(window.location.hash, standalone)));
  const [asked, setScreen] = useState(() => {
    if (kept && !linked) {
      return kept;
    }
    if (administration) {
      return linkedScreen(window.location.hash);
    }
    if (linkedApi) {
      return 'catalogue';
    }
    return linked ? 'review' : openingScreen(window.location.hash, standalone, space.none && space.administers);
  });
  // Inside a host page, « #admin » is alone: nothing of a team is read.
  const alone = administration && !standalone;
  // A person of no team space reads « Rejoindre un espace » (A2.10) in place of the screens of a team; one who administers the instance
  // arrives on the Administration (A3.4). Both are pages of standalone Foundry: inside Microcks, a notice leads there.
  const outside = space.none && !alone;
  const landing = space.administers && standalone ? 'admin' : 'join';
  const screen = outside && !BEYOND_THE_SPACE.has(asked) && !portalPage(asked) ? landing : asked;
  const [focusItem, setFocusItem] = useState<string | null>(() => {
    try {
      return linked ? decodeURIComponent(window.location.hash.slice(1)) || null : null;
    } catch {
      return null;
    }
  });
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The proposal under review: the Review shows it, and its coverage fills zone 7 of the Overview.
  // « #admin » opens nothing tied to a linked proposal.
  const [proposalId, setProposalId] = useState<string | undefined>(administration ? undefined : linked);
  // The screens that cannot open yet: without a team space, or the Review without a proposal.
  const waiting: Record<string, boolean> = outside ? NEEDS_A_SPACE : { review: !proposalId };
  // How to send again the generation that created the proposal shown, asking the AI again (E1.7), for the Review.
  const [regeneration, setRegeneration] = useState<Regeneration | null>(null);
  // The proposal's own figure beside the Review, until what waits in the team space is known.
  const [pending, setPending] = useState<number | null>(null);
  // Where a pull request may be opened, from the Review and from its Preview.
  const team = useRepositories(api, Boolean(proposalId));
  // Standalone: the first launch of the team space and the Connections panel (§19 « Foundry autonome », zone 2).
  const connections = useConnections(api, standalone && !alone && !outside);
  // A team space without configuration opens on its first launch (E5.6), unless a link opened a proposal the
  // « Changements » page of an API or the Administration: the link wins.
  const firstLaunch = connections.setup?.firstLaunch === true;
  useEffect(() => {
    if (firstLaunch && !linked && !linkedApi && !administration) {
      setScreen('onboarding');
    }
  }, [firstLaunch, linked, linkedApi, administration]);
  // An API the search of the top bar found, or whose points ask for examples: Generate opens with it chosen.
  const [picked, setPicked] = useState<{ name: string; version: string } | null>(null);
  // The contract whose points lead to its audit finding: the Audit opens on it, until another screen is shown.
  const [auditOf, setAuditOf] = useState<{ name: string; version: string } | null>(null);
  // The type of finding the Overview leads to: « Quality » opens filtered on it, until another screen is shown.
  const [findingType, setFindingType] = useState<string | null>(null);
  useOnChange([screen], () => {
    if (screen !== 'audit') {
      setAuditOf(null);
      setFindingType(null);
    }
  });
  // A name of the catalogue the search of the top bar found (EP-001-S05): the catalogue opens on the page of its API, on
  // the tab « Agent » for a skill, or of its operation, anew for each choice, and no longer once another screen is shown.
  // A notice to the consumers of the Overview opens the « Changements » page of its API the same way (FR-303).
  const [found, setFound] = useState<{ page?: 'operations' | 'changes' | 'agent' | 'quality'; name: string; operation: string | null; round: number } | null>(
    linkedApi ? { page: 'changes', name: linkedApi, operation: null, round: 0 } : null);
  useOnChange([screen], () => {
    if (screen !== 'catalogue') {
      setFound(null);
    }
  });
  // An entry of the top bar of the portal opens its page anew, even from the page of an API under it (EP-001-S17).
  const [visit, setVisit] = useState(0);
  const openPortalPage = (page: string) => {
    setFound(null);
    setVisit(last => last + 1);
    setScreen(page);
  };
  // The figure beside « Quality », the findings of the audit, the divergences still to follow and what the contracts lack for an
  // agent, then what waits for a decision in the team space, beside the Review.
  const audits = useAudits(api, alone || outside);
  const divergences = useDivergences(api, !alone && !outside, connections.round);
  const agentFindings = useAgentFindings(api, !alone && !outside);
  const findings = waitingFindings(label, { audits, agents: agentFindings, divergences });
  const quality = findings.audited || findings.total > 0 ? findings.total : undefined;
  const { open, refreshOpen } = useOpenProposals(api, alone || outside);
  const summarize = useCallback((own: number) => {
    setPending(own);
    refreshOpen();
  }, [refreshOpen]);
  // A refusal belongs to the calls it answered: a new API or proposal starts without it.
  useOnChange([api, proposalId], () => setRefusal(null));
  // Why a proposal could not be read: it stays visible on the screen the person came back to, until another proposal is
  // opened.
  const [unreadable, setUnreadable] = useState<Refusal | null>(null);
  useOnChange([api], () => setUnreadable(null));
  const { settings, reread } = useTeamSpace(api, alone || outside, setRefusal);
  const frame = useDownloadLinks<HTMLDivElement>(host, session, space.spaces.length > 1 ? space.chosen : undefined, setRefusal);

  // A team space as it is written: its name with its identifier (A2.2).
  const written = (id: string) => spaceText(id, space.nameOf(id));
  const teamSpace = settings ? written(settings.teamSpace) : undefined;
  // The team space whose members the Administration was asked for: the rights open on it, and lead back.
  const [membersOf, setMembersOf] = useState<string | null>(null);
  useOnChange([screen], () => {
    if (screen !== 'rights') {
      setMembersOf(null);
    }
  });

  // Another space opens a new workspace. The proposal a review link opened stays in the space left; one that could not be read
  // here is asked again there, since the link does not name its space.
  const chooseSpace = (chosen: string) => {
    if (proposalId) {
      window.history.replaceState(null, '', window.location.pathname);
    }
    onLeave(keptScreen(screen));
    space.choose(chosen);
  };

  // The tutorial, on demand: the tour the person chose (the tour of a page or a main journey) and its step, null while it
  // is closed. Each step shows its screen, unless that screen waits for a proposal.
  const [tour, setTour] = useState<{ id: string; index: number } | null>(null);
  const touring = tour ? tourOf(tour.id, standalone) : null;
  // The page of an API, open in place of the catalogue or of its recent changes, has its own tour: the screen the
  // tutorial sees is then « api ».
  const [apiPage, setApiPage] = useState(false);
  const shown = apiPage && cataloguePage(screen) ? 'api' : screen;
  const goToStep = (id: string, index: number) => {
    const chosen = tourOf(id, standalone);
    if (!chosen) {
      return;
    }
    const at = clamped(index, chosen.steps.length);
    const step = chosen.steps[at];
    setTour({ id, index: at });
    if (!step || !reachable(step, Boolean(proposalId)) || step.screen === shown) {
      return;
    }
    // The screen that holds the step: the catalogue for the page of an API, where the person opens the API they choose.
    const holder = holderOf(step.screen);
    if (holder === screen && shown === screen) {
      return;
    }
    if (portalPage(holder)) {
      openPortalPage(holder);
    } else {
      setScreen(holder);
    }
  };

  // The first launch shows no navigation: its screen spans the page.
  const navigation = !alone && screen !== 'onboarding';
  const portal = standalone && portalPage(screen);
  // Standalone, the menu of the team stays on every page, beside the catalogue too; who belongs to no team has none, but for the
  // Administration of who administers the instance. On a narrow screen, a button of the top bar opens it.
  const standing = {
    disabled: waiting,
    counts: {
      ...(proposalId || open ? { review: open?.pendingItems ?? pending ?? 0 } : {}),
      ...(quality !== undefined ? { audit: quality } : {})
    }
  };
  const named = membersOf ? 'admin' : screen;
  const entries = standalone ? menuEntries(label, named, { member: !outside, administers: space.administers }, standing) : hostEntries(label, screen, standing);
  const menu = navigation && entries.length > 0;
  const narrow = useNarrow() && standalone;
  // The page of an API has tabs of its own, and the members of a space open from the Administration.
  const tabs = standalone && navigation && shown !== 'api' && (!outside || portal) ? screenTabs(label, named, standing) : null;
  const openScreen = (chosen: string) => (portalPage(chosen) ? openPortalPage(chosen) : setScreen(chosen));
  const menuOf = (held: typeof entries, close?: () => void) => (
    <NavigationScreen labels={speech.labels} entries={held} inOneRow={!standalone}
      onScreen={chosen => {
        close?.();
        openScreen(chosen);
      }}
      links={outside ? undefined : connections.links}
      onConnect={() => {
        close?.();
        setScreen('onboarding');
      }} />
  );

  // The title of the page follows its screen (RGAA 8.6); a host page keeps its own.
  const titled = `ui.tab.${screen === 'preview' ? 'review' : screen}`;
  const title = titled in speech.labels ? `${label(titled)} · API Foundry` : 'API Foundry';
  useEffect(() => {
    if (standalone) {
      document.title = title;
    }
  }, [standalone, title]);

  // What the person is here, under their name in their account.
  const member = space.chosen ? written(space.chosen) : teamSpace;
  const membership = member ? label('ui.account.member', member) : label('ui.account.noTeam');
  const tutorial = (close?: () => void) => (navigation && (standalone || !outside) ? (
    <TutorialLauncherScreen labels={speech.labels} screen={shown} standalone={standalone} closed={outside ? NEEDS_A_SPACE : undefined} onStart={id => {
      close?.();
      goToStep(id, 0);
    }} />
  ) : null);

  return (
    <div ref={frame} className={`foundry${standalone ? ' standalone' : ''}${menu && !narrow ? '' : ' without-navigation'}`} lang={speech.language}>
      <TopBar standalone={standalone} label={label} onHome={() => openPortalPage(LANDING)}
        menu={menu && narrow ? <MenuDialog label={label} renderMenu={close => menuOf([...companyEntries(label, screen), ...entries], close)} /> : null}
        place={outside && standalone ? (
          <button type="button" className="secondary" aria-current={screen === 'join' ? 'page' : undefined} onClick={() => setScreen('join')}>{label('ui.top.join')}</button>
        ) : (
          <TeamPicker label={label} spaces={space.spaces.map(id => ({ id, text: written(id) }))} chosen={space.chosen ?? teamSpace} onSpace={chooseSpace}
            onJoin={standalone ? () => setScreen('join') : undefined} />
        )}
        account={(
          <AccountMenu label={label} language={language} membership={membership}
            renderTutorial={tutorial}
            renderScreens={close => ['my-agents', 'tokens'].map(page => (
              <button key={page} type="button" className="entry" aria-current={screen === page ? 'page' : undefined} onClick={() => {
                close();
                setScreen(page);
              }}>{label(`ui.tab.${page}`)}</button>
            ))} />
        )}>
        {standalone ? (
          <CompanyNavigation label={label} entries={companyEntries(label, screen)} onEntry={openPortalPage} renderAgent={close => (
            <AgentLinkScreen api={api} labels={speech.labels} outside={outside} onRefusal={setRefusal}
              onJoin={() => {
                close();
                setScreen('join');
              }}
              onMore={() => {
                close();
                openPortalPage('agents');
              }} />
          )} />
        ) : tutorial()}
        {standalone ? (
          <SearchScreen api={api} labels={speech.labels} page={document} disabled={waiting} slash={portal} onScreen={setScreen}
            onApi={chosen => {
              setPicked({ ...chosen });
              setScreen('generate');
            }}
            onFound={chosen => {
              setFound(last => ({ page: chosen.kind === 'skill' ? 'agent' : 'operations', name: chosen.api, operation: chosen.operation, round: (last?.round ?? 0) + 1 }));
              setScreen('catalogue');
            }} />
        ) : null}
      </TopBar>
      {portal ? null : <TeamSpaceLine settings={settings} teamSpace={teamSpace} label={label} />}
      {menu && !narrow ? <div className="sidebar">{menuOf(entries)}</div> : null}
      <main id={CONTENT} tabIndex={-1}>
        {tabs ? <ScreenTabs name={tabs.name} tabs={tabs.tabs} onScreen={openScreen} /> : null}
        {space.readOnly && space.chosen && !BEYOND_THE_SPACE.has(screen) ? <ReaderNotice label={label} teamSpace={written(space.chosen)} givenApis={space.givenApis} /> : null}
        {showsWithoutMicrocks(connections.setup, screen) ? (
          <WithoutMicrocksBanner label={label} onConnect={() => setScreen('onboarding')} />
        ) : null}
        {screen === 'onboarding' ? (
          <OnboardingScreen api={api} labels={speech.labels} setup={connections.setup} written={written}
            onFinished={recorded => {
              connections.recorded(recorded);
              setScreen(HOME);
              reread();
            }}
            onSkip={() => setScreen(HOME)} onRefusal={setRefusal} />
        ) : null}
        {screen === 'join' && !standalone ? <NoSpaceNotice label={label} /> : null}
        {screen === 'join' && standalone ? <JoinScreen api={api} labels={speech.labels} outside={outside} onAnswered={space.askAgain} /> : null}
        {outside ? null : <div hidden={screen !== 'generate'}>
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
        </div>}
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
        {screen === 'audit' ? (
          <QualityScreen api={api} saveFile={saveText} labels={speech.labels} opening={auditOf} openingType={findingType} divergences={divergences} agents={agentFindings}
            onScore={standalone ? name => {
              setFound(last => ({ page: 'quality', name, operation: null, round: (last?.round ?? 0) + 1 }));
              setScreen('catalogue');
            } : undefined}
            onAudited={audits.audited} onRefusal={setRefusal} />
        ) : null}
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
            saveFile={saveText}
            labels={speech.labels}
            language={speech.language}
            teamSpace={teamSpace}
            inMicrocks={!standalone}
            onNamed={space.askAgain}
            onMembers={named => {
              setMembersOf(named);
              setScreen('rights');
            }}
            onBack={() => setScreen('context')}
            onRefusal={setRefusal}
          />
        ) : null}
        {screen === 'rights' ? (
          <RightsScreen api={api} labels={speech.labels} teamSpace={membersOf ?? space.chosen} onDecided={space.askAgain}
            onBack={membersOf ? () => setScreen('admin') : undefined} onRefusal={setRefusal} />
        ) : null}
        {screen === 'catalogue' || screen === 'changes' ? (
          <CatalogueWithChanges key={`${screen} ${visit} ${found?.round ?? 0}`} api={api} labels={speech.labels} onRefusal={setRefusal}
            opening={found} home={screen} teamSpace={space.chosen ? written(space.chosen) : undefined} onApiPage={setApiPage}
            onGenerate={outside ? undefined : contract => {
              setPicked(contract);
              setScreen('generate');
            }}
            onAudit={outside ? undefined : contract => {
              setAuditOf(contract);
              setScreen('audit');
            }} />
        ) : null}
        {screen === 'agents' ? <AgentsScreen api={api} labels={speech.labels} onRefusal={setRefusal} onCli={() => openPortalPage('cli')} /> : null}
        {screen === 'cli' ? <CliScreen api={api} labels={speech.labels} onRefusal={setRefusal} onAgents={() => openPortalPage('agents')} onTokens={() => setScreen('tokens')} /> : null}
        {screen === 'my-agents' ? (
          <MyAgentsScreen api={api} labels={speech.labels} spaces={space.spaces.map(id => ({ id, text: written(id) }))} onRefusal={setRefusal}
            onConnect={() => window.location.assign('/?from=my-agents#connect-agent')} />
        ) : null}
        {screen === 'tokens' ? (
          <TokensScreen api={api} labels={speech.labels} spaces={space.spaces.map(id => ({ id, text: written(id), administered: space.administered(id) }))}
            teamSpace={space.chosen} onRefusal={setRefusal} />
        ) : null}
        {screen === 'settings' ? (
          <SettingsScreen api={api} labels={speech.labels} teamSpace={teamSpace} onRefusal={setRefusal} />
        ) : null}
        {screen === HOME ? (
          <OverviewScreen
            api={api}
            labels={speech.labels}
            language={speech.language}
            proposalId={proposalId}
            onRefusal={setRefusal}
            findings={findings}
            teamSpace={member}
            onQuality={type => {
              setFindingType(type);
              setScreen('audit');
            }}
            onChanges={name => {
              setFound(last => ({ page: 'changes', name, operation: null, round: (last?.round ?? 0) + 1 }));
              setScreen('catalogue');
            }}
          />
        ) : null}
        <p id="refusal" className="refusal" role="alert">{refusalText(speech.labels, refusal ?? unreadable ?? speech.refusal)}</p>
      </main>
      {tour && touring && navigation ? (
        <TutorialScreen labels={speech.labels} tour={touring} index={tour.index} screen={shown} hasProposal={Boolean(proposalId)}
          onStep={index => goToStep(tour.id, index)} onClose={() => setTour(null)} />
      ) : null}
    </div>
  );
};
