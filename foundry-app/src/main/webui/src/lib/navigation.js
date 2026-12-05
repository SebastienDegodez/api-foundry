// The navigation of Foundry standalone (PRD §19 « Foundry autonome », zones 1
// and 2): the screens grouped as the mock-up groups them, the search of the
// top bar and the Connections panel. Foundry decides; these helpers only
// shape what the page already read from the HTTP resources.

export const HOME = 'overview';

// Zone 2: Overview first, then the screens by what they are for.
export const GROUPS = [
  { key: 'build', screens: ['generate', 'review', 'workflows'] },
  { key: 'check', screens: ['divergences', 'audit'] },
  { key: 'configure', screens: ['sources', 'context', 'settings'] },
  { key: 'administration', screens: ['admin'] }
];

export const SCREENS = [HOME, ...GROUPS.flatMap(group => group.screens)];

// The screen a link opens standalone: « #generate » opens Generate; any
// other link, or one to the Review, which needs a proposal, opens the Overview.
export function linkedScreen(hash) {
  const named = String(hash ?? '').replace(/^#/, '');
  return SCREENS.includes(named) && named !== 'review' ? named : HOME;
}

// The label of each screen's entry.
export function screenLabel(label, screen) {
  return label(`ui.tab.${screen}`);
}

// The screen the Review entry stands for: the review and its preview.
export function current(screen, entry) {
  return screen === entry || (entry === 'review' && screen === 'preview');
}

// At most this many results under the search field.
export const MOST_RESULTS = 8;

// Lower case, without accents, so that « generer » finds « Générer ».
function folded(text) {
  return String(text ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim();
}

// Zone 1: the screens, then the APIs of Microcks, whose name holds every word
// typed, in any order; none for an empty search. A screen that cannot open
// yet (Review without a proposal) is not offered.
export function searchResults(label, query, apis = [], disabled = {}) {
  const words = folded(query).split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return [];
  }
  const matches = text => words.every(word => folded(text).includes(word));
  const screens = SCREENS.filter(screen => !disabled[screen]).map(screen => ({ kind: 'screen', key: `screen ${screen}`, screen,
    text: screenLabel(label, screen) })).filter(result => matches(result.text));
  const found = apis.map(api => ({ kind: 'api', key: `api ${api.name} ${api.version}`, api,
    text: `${api.name} ${api.version}` })).filter(result => matches(result.text));
  return [...screens, ...found].slice(0, MOST_RESULTS);
}

// The result that follows (or precedes) the one chosen with the arrow keys,
// wrapping around; -1 when there is none.
export function moved(index, step, count) {
  if (count === 0) {
    return -1;
  }
  return (index + step + count) % count;
}

// Zone 2, Connections: what the page read of Microcks, of the repository and
// of the traffic. Microcks is « none » when the first launch skipped it,
// « unavailable » when it does not answer, « unknown » before it was asked;
// the traffic « receiving » once a contract counted a call, « unavailable »
// when the coverage does not answer.
export function connections({ setup, microcks, traffic }) {
  return {
    microcks: microcksState(setup, microcks),
    repository: setup?.repository ?? null,
    forge: setup?.forge ?? 'github',
    traffic: trafficState(traffic)
  };
}

function microcksState(setup, microcks) {
  if (setup?.withoutMicrocks) {
    return 'none';
  }
  if (microcks === undefined) {
    return 'unknown';
  }
  return microcks === null ? 'unavailable' : 'connected';
}

function trafficState(traffic) {
  if (traffic === undefined) {
    return 'unknown';
  }
  if (traffic === null) {
    return 'unavailable';
  }
  return (traffic?.apis ?? []).some(api => api.calls > 0) ? 'receiving' : 'silent';
}
