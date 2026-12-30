import type { Label } from '../kernel/labels';
// The navigation of Foundry standalone (PRD §19 « Foundry autonome », zones 1
// and 2): the menu of a team, the tabs of the screens it gathers, the search of the
// top bar and the Connections panel. Foundry decides; these helpers only
// shape what the page already read from the HTTP resources.

// The first screen of a team; inside Microcks, the one Foundry opens on.
export const HOME = 'overview';
// Where everybody arrives standalone: the catalogue of their company.
export const LANDING = 'catalogue';

// An entry of the menu of a team, under the screen it opens, and the screens it gathers in tabs, in their order.
type MenuEntry = { screen: string; name: string; tabs: string[] };
const TEAM_MENU: MenuEntry[] = [
  { screen: HOME, name: 'ui.tab.overview', tabs: [] },
  { screen: 'audit', name: 'ui.tab.audit', tabs: [] },
  { screen: 'generate', name: 'ui.nav.examples', tabs: ['generate', 'review'] },
  { screen: 'workflows', name: 'ui.tab.workflows', tabs: [] },
  { screen: 'settings', name: 'ui.tab.settings', tabs: ['settings', 'sources', 'context', 'rights'] }
];
// The one that comes after them for who administers the instance.
const ADMINISTRATION: MenuEntry = { screen: 'admin', name: 'ui.nav.administration', tabs: [] };
// The entry of the whole company: the catalogue and its recent changes, in tabs.
const CATALOGUE: MenuEntry = { screen: LANDING, name: 'ui.tab.catalogue', tabs: [LANDING, 'changes'] };

// The screens inside a host page, in one row.
const HOST_SCREENS = [HOME, 'generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings'];

// The pages of the portal (EP-001-S17), for the whole company: who belongs to no team opens them too. The page of an
// API or of one of its operations opens inside the catalogue. « Connecter un agent » (EP-002-S03) shows how
// to connect an agent to API Foundry MCP, and leads to « La CLI de vos API » (FR-501).
const AGENT_PAGES = ['agents', 'cli'];
const PORTAL_PAGES = [...CATALOGUE.tabs, ...AGENT_PAGES];

export const SCREENS = [HOME, LANDING, 'generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings', 'admin', 'rights',
  'my-agents', 'tokens', 'join', 'changes', ...AGENT_PAGES];

// The screens another one took over: their links still lead there. What « Qualité des API » compared is read on the page of each API.
const MOVED: Record<string, string> = { divergences: 'audit', quality: LANDING };

// The screen a link opens standalone: « #generate » opens Generate; any
// other link, or one to the Review, which needs a proposal, opens the screen the person arrives on.
export function linkedScreen(hash: string | null | undefined, landing = LANDING) {
  const written = String(hash ?? '').replace(/^#/, '');
  const named = MOVED[written] ?? written;
  return SCREENS.includes(named) && named !== 'review' ? named : landing;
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

// Whether a screen is the one an entry opens; the Preview is a step of the Review.
function opens(screen: string, entry: string) {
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

// The screen the page opens on: standalone, the one its link names (« #generate »); inside Microcks,
// the Overview. Without a link, everybody arrives on the catalogue, but who administers the instance and belongs to no team: they come
// for the Administration (A3.4). The Review has no link of its own: it needs a proposal (« ?proposal=<id> », or one Generate created).
export function openingScreen(hash: string | null | undefined, standalone: boolean, onlyAdministers = false) {
  return standalone ? linkedScreen(hash, onlyAdministers ? ADMINISTRATION.screen : LANDING) : HOME;
}

// A count is the figure beside the entry (what waits for a decision on the Review); disabled, a screen that cannot open yet
// (the Review without a proposal).
export type NavigationEntry = { screen: string; text: string; current: boolean; disabled: boolean; count: number | null };
export type Standing = { disabled?: Record<string, boolean> | undefined; counts?: Record<string, number> | undefined };

const entry = (label: Label, open: string, screen: string, { disabled = {}, counts = {} }: Standing): NavigationEntry => ({
  screen, text: screenLabel(label, screen), current: opens(open, screen), disabled: disabled[screen] === true, count: counts[screen] ?? null
});

const menuEntry = (label: Label, open: string, { screen, name, tabs }: MenuEntry, { counts = {} }: Standing): NavigationEntry => ({
  screen,
  text: label(name),
  current: [screen, ...tabs].some(gathered => opens(open, gathered)),
  disabled: false,
  // What waits in one of its tabs.
  count: [screen, ...tabs].map(gathered => counts[gathered]).find(count => count !== undefined) ?? null
});

// The menu on the left of every page, standalone: the screens of the team, none for who belongs to none; then the Administration, for
// who administers the instance.
export function menuEntries(label: Label, open: string, { member, administers }: { member: boolean; administers: boolean }, standing: Standing = {}): NavigationEntry[] {
  return [...(member ? TEAM_MENU : []), ...(administers ? [ADMINISTRATION] : [])].map(shown => menuEntry(label, open, shown, standing));
}

// The same screens inside a host page, one by one in a row.
export function hostEntries(label: Label, open: string, standing: Standing = {}): NavigationEntry[] {
  return HOST_SCREENS.map(screen => entry(label, open, screen, standing));
}

// The tabs of the screen open and what gathers them; none for a screen on its own. A tab bears the name of its screen, but for the one
// that gives its name to the others.
export function screenTabs(label: Label, open: string, standing: Standing = {}): { name: string; tabs: NavigationEntry[] } | null {
  const gathering = [...TEAM_MENU, CATALOGUE].find(({ tabs }) => tabs.some(tab => opens(open, tab)));
  return gathering ? {
    name: label(gathering.name),
    tabs: gathering.tabs.map(tab => {
      const shown = entry(label, open, tab, standing);
      return screenLabel(label, tab) === label(gathering.name) ? { ...shown, text: label(`ui.nav.first.${tab}`) } : shown;
    })
  } : null;
}

// Whether a screen is a page of the portal, which who belongs to no team opens too.
export function portalPage(screen: string) {
  return PORTAL_PAGES.includes(screen);
}

// Whether a screen is the catalogue or its recent changes, in which the page of an API opens.
export function cataloguePage(screen: string) {
  return CATALOGUE.tabs.includes(screen);
}

// What the whole company shares, in the top bar of every page: the catalogue, and how to connect an agent.
export function companyEntries(label: Label, open: string): NavigationEntry[] {
  return [menuEntry(label, open, CATALOGUE, {}), { ...entry(label, open, 'agents', {}), current: AGENT_PAGES.includes(open) }];
}

// The screen another team opens on when the person changes team from this one: the same, but for a screen that holds the work of the team left.
export function keptScreen(screen: string): string {
  return ['review', 'preview', 'onboarding'].includes(screen) ? HOME : screen;
}
