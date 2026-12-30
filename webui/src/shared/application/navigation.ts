import type { Label } from '../kernel/labels';
// The navigation of Foundry standalone (PRD §19 « Foundry autonome », zones 1
// and 2): the screens grouped as the mock-up groups them, the search of the
// top bar and the Connections panel. Foundry decides; these helpers only
// shape what the page already read from the HTTP resources.

export const HOME = 'overview';

// Zone 2: Overview first, then the screens by what they are for; the Portal (the catalogue) first, standalone only.
export const GROUPS: { key: string; screens: string[] }[] = [
  { key: 'portal', screens: ['catalogue'] },
  { key: 'build', screens: ['generate', 'review', 'workflows'] },
  { key: 'check', screens: ['audit'] },
  { key: 'configure', screens: ['sources', 'context', 'settings'] },
  { key: 'administration', screens: ['admin', 'rights'] },
  { key: 'account', screens: ['my-agents', 'tokens', 'join'] }
];

// The pages of the portal (EP-001-S17): without the sidebar of the tooling screens. The page of an
// API or of one of its operations opens inside the catalogue, under its entry. « Connecter un agent » (EP-002-S03) shows how
// to connect an agent to API Foundry MCP.
export const PORTAL_PAGES = ['catalogue', 'changes', 'quality', 'agents'];

// Those about the APIs, in a row under the top bar; the page of an API or of one of its operations opens under one of them.
export const CATALOGUE_PAGES = ['catalogue', 'changes', 'quality'];

// The pages of the portal another one leads to, under its entry: « La CLI de vos API » (FR-501) opens from « Connecter un agent ».
const PORTAL_INNER_PAGES: Record<string, string> = { cli: 'agents' };

// The recent changes, the quality of the APIs, the page for agents and the one of the command line are pages of the portal only: no entry of the
// tooling navigation.
export const SCREENS = [HOME, ...GROUPS.flatMap(group => group.screens), 'changes', 'quality', 'agents', 'cli'];

// The screens another one took over: their links still lead there.
const MOVED: Record<string, string> = { divergences: 'audit' };

// The screen a link opens standalone: « #generate » opens Generate; any
// other link, or one to the Review, which needs a proposal, opens the Overview.
export function linkedScreen(hash: string | null | undefined) {
  const written = String(hash ?? '').replace(/^#/, '');
  const named = MOVED[written] ?? written;
  return SCREENS.includes(named) && named !== 'review' ? named : HOME;
}

// The API whose page « Changements » a link opens, standalone: « #changes/acme-payments », as the changelog of an SDK links
// to a migration guide (EP-007); none for any other link, or a name that cannot be read.
export function linkedChanges(hash: string | null | undefined, standalone: boolean) {
  const named = /^#changes\/(.+)$/.exec(String(hash ?? ''))?.[1];
  if (!standalone || named === undefined) {
    return null;
  }
  try {
    return decodeURIComponent(named);
  } catch {
    return null;
  }
}

// The label of each screen's entry.
export function screenLabel(label: Label, screen: string) {
  return label(`ui.tab.${screen}`);
}

// The screen the Review entry stands for: the review and its preview.
export function current(screen: string, entry: string) {
  return screen === entry || (entry === 'review' && screen === 'preview');
}

// At most this many results under the search field.
export const MOST_RESULTS = 8;

// Lower case, without accents, so that « generer » finds « Générer ».
function folded(text: unknown) {
  return String(text ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim();
}

// Zone 1: the screens, then the APIs of Microcks, whose name holds every word
// typed, in any order; none for an empty search. A screen is also found by the names it had
// (ui.tab.<screen>.also). A screen that cannot open
// yet (Review without a proposal) is not offered, nor an API while Generate,
// where it opens, cannot.
export function searchResults<A extends { name: string; version: string }>(label: Label, query: string, apis: A[] = [],
  disabled: Record<string, boolean> = {}): SearchResult<A>[] {
  const words = folded(query).split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return [];
  }
  const matches = (text: string) => {
    const name = folded(text);
    return words.every(word => name.includes(word));
  };
  const screens = SCREENS.filter(screen => !disabled[screen]).map(screen => ({ kind: 'screen' as const, key: `screen ${screen}`, screen,
    text: screenLabel(label, screen) })).filter(result => matches(result.text) || formerNames(label, result.screen).some(matches));
  const found = (disabled.generate ? [] : apis).map(api => ({ kind: 'api' as const, key: `api ${api.name} ${api.version}`, api,
    text: `${api.name} ${api.version}` })).filter(result => matches(result.text));
  return [...screens, ...found].slice(0, MOST_RESULTS);
}

// The names a screen had, separated by commas; none for most of them.
function formerNames(label: Label, screen: string): string[] {
  const key = `ui.tab.${screen}.also`;
  const names = label(key);
  return names === key ? [] : names.split(',');
}

// The result that follows (or precedes) the one chosen with the arrow keys,
// wrapping around; -1 when there is none.
export function moved(index: number, step: number, count: number) {
  if (count === 0) {
    return -1;
  }
  return (index + step + count) % count;
}

// What the page read of the first launch: whether Microcks was skipped, the repository and its forge.
export type Setup = { withoutMicrocks?: boolean; repository?: string | null; forge?: string | null };

export type ConnectionsRead = {
  setup?: Setup | null;
  // undefined until asked, null when Microcks does not answer.
  microcks?: unknown;
  traffic?: { apis?: { calls: number }[] } | null;
};

export type SearchResult<A> =
  | { kind: 'screen'; key: string; screen: string; text: string }
  | { kind: 'api'; key: string; api: A; text: string };

// Zone 2, Connections: what the page read of Microcks, of the repository and
// of the traffic. Microcks is « none » when the first launch skipped it,
// « unavailable » when it does not answer, « unknown » before it was asked;
// the traffic « receiving » once a contract counted a call, « unavailable »
// when the coverage does not answer.
export function connections({ setup, microcks, traffic }: ConnectionsRead) {
  return {
    microcks: microcksState(setup, microcks),
    repository: setup?.repository ?? null,
    forge: setup?.forge ?? 'github',
    traffic: trafficState(traffic)
  };
}

function microcksState(setup: Setup | null | undefined, microcks: unknown) {
  if (setup?.withoutMicrocks) {
    return 'none';
  }
  if (microcks === undefined) {
    return 'unknown';
  }
  return microcks === null ? 'unavailable' : 'connected';
}

function trafficState(traffic: { apis?: { calls: number }[] } | null | undefined) {
  if (traffic === undefined) {
    return 'unknown';
  }
  if (traffic === null) {
    return 'unavailable';
  }
  return (traffic?.apis ?? []).some(api => api.calls > 0) ? 'receiving' : 'silent';
}

// The screens the React front shows so far; the others come with their own issues.
export const AVAILABLE_SCREENS = [HOME, 'catalogue', 'changes', 'quality', 'agents', 'cli', 'generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings', 'admin', 'rights', 'my-agents', 'tokens', 'join'];

// The screen the page opens on: standalone, the one its link names (« #generate ») when it is built; inside Microcks,
// the Overview. The Review has no link of its own: it needs a proposal (« ?proposal=<id> », or one Generate created).
export function openingScreen(hash: string | null | undefined, standalone: boolean, available: string[] = AVAILABLE_SCREENS) {
  const linked = standalone ? linkedScreen(hash) : HOME;
  return available.includes(linked) ? linked : HOME;
}

// A count is the figure beside the entry (what waits for a decision on the Review); disabled, a screen that cannot open yet
// (the Review without a proposal).
export type NavigationEntry = { screen: string; text: string; current: boolean; disabled: boolean; count: number | null };
export type NavigationGroup = { key: string; heading: string | null; entries: NavigationEntry[] };

// The screens of standalone Foundry only: inside a host page they are no entry.
const STANDALONE_ONLY = new Set(['admin', 'rights', 'my-agents', 'tokens', 'join', 'catalogue']);

// Zone 2: the Overview first, then the screens by what they are for (grouped, standalone), or all in one row (inside a
// host page, where the Administration and the catalogue are not entries). Only the screens available are offered.
export function navigationEntries(label: Label, screen: string, grouped: boolean, available: string[] = AVAILABLE_SCREENS,
  disabled: Record<string, boolean> = {}, counts: Record<string, number> = {}) {
  const entry = (name: string): NavigationEntry => ({
    screen: name, text: screenLabel(label, name), current: current(screen, name), disabled: disabled[name] === true, count: counts[name] ?? null
  });
  const shown = GROUPS.map(group => ({
    key: group.key,
    entries: group.screens.filter(name => available.includes(name) && (grouped || !STANDALONE_ONLY.has(name))).map(entry)
  })).filter(group => group.entries.length > 0);
  return {
    home: entry(HOME),
    groups: grouped
      ? shown.map((group): NavigationGroup => ({ ...group, heading: label(`ui.nav.${group.key}`) }))
      : [{ key: 'all', heading: null, entries: shown.flatMap(group => group.entries) } satisfies NavigationGroup]
  };
}

// Whether a screen is a page of the portal, which shows the top bar of the portal and no sidebar.
export function portalPage(screen: string) {
  return PORTAL_PAGES.includes(screen) || screen in PORTAL_INNER_PAGES;
}

export type PortalEntry = { screen: string; text: string; current: boolean };

// The pages of the catalogue, the one open current.
export function portalEntries(label: Label, screen: string): PortalEntry[] {
  return CATALOGUE_PAGES.map(page => ({ screen: page, text: screenLabel(label, page), current: page === screen }));
}

// What the whole company shares, in the top bar of every page: the catalogue, and how to connect an agent.
export function companyEntries(label: Label, screen: string): PortalEntry[] {
  return [
    { screen: 'catalogue', text: screenLabel(label, 'catalogue'), current: CATALOGUE_PAGES.includes(screen) },
    { screen: 'agents', text: screenLabel(label, 'agents'), current: (PORTAL_INNER_PAGES[screen] ?? screen) === 'agents' }
  ];
}

// The screen another team opens on when the person changes team from this one: the same, but for a screen that holds the work of the team left.
export function keptScreen(screen: string): string {
  return ['review', 'preview', 'onboarding'].includes(screen) ? HOME : screen;
}
