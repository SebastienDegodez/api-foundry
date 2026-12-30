import { describe, expect, it } from 'vitest';
import { AVAILABLE_SCREENS, GROUPS, HOME, MOST_RESULTS, PORTAL_PAGES, SCREENS, connections, current, linkedChanges, linkedScreen, moved, navigationEntries, openingScreen,
  companyEntries, keptScreen, portalEntries, portalPage, searchResults }
  from './navigation';

const LABELS = {
  'ui.tab.overview': 'Vue d\'ensemble', 'ui.tab.generate': 'Générer', 'ui.tab.review': 'Revue',
  'ui.tab.workflows': 'Workflows', 'ui.tab.audit': 'Qualité', 'ui.tab.audit.also': 'Audit,Contrat vs trafic',
  'ui.tab.sources': 'Sources', 'ui.tab.context': 'Contexte', 'ui.tab.settings': 'Réglages',
  'ui.tab.admin': 'Fournisseurs d\'IA'
};
const label = (key: string) => (LABELS as Record<string, string>)[key] ?? key;

describe('the navigation of Foundry standalone (PRD §19, zones 1 and 2)', () => {
  it('opens on the Overview, then groups the screens as the mock-up does', () => {
    expect(HOME).toBe('overview');
    expect(GROUPS.map((group: any) => group.key)).toEqual(['portal', 'build', 'check', 'configure', 'administration', 'account']);
    expect(SCREENS).toEqual(['overview', 'catalogue', 'generate', 'review', 'workflows', 'audit', 'sources',
      'context', 'settings', 'admin', 'rights', 'my-agents', 'tokens', 'join', 'changes', 'quality', 'agents', 'cli']);
  });

  it('opens the screen a link names, else the Overview', () => {
    expect(linkedScreen('#generate')).toBe('generate');
    expect(linkedScreen('#sources')).toBe('sources');
    expect(linkedScreen('#POST /orders nominal')).toBe('overview');
    expect(linkedScreen('')).toBe('overview');
    expect(linkedScreen(undefined)).toBe('overview');
  });

  it('opens the « Changements » page of the API a link names, standalone only', () => {
    expect(linkedChanges('#changes/acme-payments', true)).toBe('acme-payments');
    expect(linkedChanges('#changes/Order%20API%2F2', true)).toBe('Order API/2');
    expect(linkedChanges('#changes/acme-payments', false)).toBeNull();
    expect(linkedChanges('#changes', true)).toBeNull();
    expect(linkedChanges('#changes/%', true)).toBeNull();
    expect(linkedChanges(undefined, true)).toBeNull();
  });

  it('marks the Review entry current on the review and on its preview', () => {
    expect(current('preview', 'review')).toBe(true);
    expect(current('review', 'review')).toBe(true);
    expect(current('preview', 'generate')).toBe(false);
    expect(current('audit', 'audit')).toBe(true);
  });

  it('finds « Quality » by its name and by those of the two screens it took over', () => {
    for (const typed of ['qualite', 'audit', 'contrat trafic']) {
      expect(searchResults(label, typed).map(result => result.key)).toEqual(['screen audit']);
    }
  });

  it('finds the screens then the APIs holding every word typed, whatever their case and accents', () => {
    const apis = [{ name: 'Order API', version: '1.3' }, { name: 'Claims API', version: '0.9' }];

    expect(searchResults(label, 'generer', apis).map((result: any) => result.text)).toEqual(['Générer']);
    expect(searchResults(label, 'api ORDER', apis)).toEqual([
      { kind: 'api', key: 'api Order API 1.3', api: apis[0], text: 'Order API 1.3' }]);
    expect(searchResults(label, 'au', apis).map((result: any) => result.kind)).toEqual(['screen']);
    expect(searchResults(label, 'api', apis).map((result: any) => result.text)).toEqual(['Order API 1.3', 'Claims API 0.9']);
    expect(searchResults(label, '  ', apis)).toEqual([]);
    expect(searchResults(label, 'payments', apis)).toEqual([]);
    expect(searchResults(label, 'audit', [], { audit: true })).toEqual([]);
    expect(searchResults(label, 'api', apis, { generate: true })).toEqual([]);
    expect(searchResults(label, 'audit')).toEqual([{ kind: 'screen', key: 'screen audit', screen: 'audit',
      text: 'Qualité' }]);
  });

  it('shows at most eight results', () => {
    const apis = Array.from({ length: 12 }, (_: any, index: any) => ({ name: `API ${index}`, version: '1' }));

    expect(searchResults(label, 'api', apis)).toHaveLength(MOST_RESULTS);
  });

  it('moves the chosen result with the arrow keys, wrapping around', () => {
    expect(moved(-1, 1, 3)).toBe(0);
    expect(moved(2, 1, 3)).toBe(0);
    expect(moved(0, -1, 3)).toBe(2);
    expect(moved(-1, -1, 3)).toBe(1);
    expect(moved(0, 1, 0)).toBe(-1);
  });

  it('says whether Microcks is connected, skipped, unavailable or not asked yet', () => {
    expect(connections({ setup: { withoutMicrocks: true }, microcks: [] }).microcks).toBe('none');
    expect(connections({ setup: {}, microcks: [] }).microcks).toBe('connected');
    expect(connections({ setup: null, microcks: null }).microcks).toBe('unavailable');
    expect(connections({ setup: null, microcks: undefined }).microcks).toBe('unknown');
  });

  it('names the repository the first launch recorded, none otherwise', () => {
    expect(connections({ setup: { repository: 'payments/payment-api' } }).repository).toBe('payments/payment-api');
    expect(connections({ setup: null }).repository).toBeNull();
    expect(connections({ setup: null }).forge).toBe('github');
    expect(connections({ setup: { forge: 'azure-devops', repository: 'contoso/Payments/order-api' } }).forge)
      .toBe('azure-devops');
  });

  it('says traffic is received once a contract counted a call', () => {
    expect(connections({ traffic: { apis: [{ calls: 0 }, { calls: 4 }] } }).traffic).toBe('receiving');
    expect(connections({ traffic: { apis: [{ calls: 0 }] } }).traffic).toBe('silent');
    expect(connections({ traffic: null }).traffic).toBe('unavailable');
    expect(connections({}).traffic).toBe('unknown');
  });
});

// Only the screens built so far are offered, whatever the link or the group says.
describe('the navigation of the React front', () => {
  const named = (key: string) => (key.startsWith('ui.tab.') ? `tab ${key.slice(7)}` : `nav ${key.slice(7)}`);

  it('offers only the screens ported so far', () => {
    expect(AVAILABLE_SCREENS).toEqual(['overview', 'catalogue', 'changes', 'quality', 'agents', 'cli', 'generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings', 'admin', 'rights', 'my-agents', 'tokens', 'join']);
  });

  it('opens a ported screen a link names standalone, else the Overview', () => {
    expect(openingScreen('#generate', true)).toBe('generate');
    expect(openingScreen('#context', true)).toBe('context');
    expect(openingScreen('#workflows', true)).toBe('workflows');
    expect(openingScreen('#context', false)).toBe('overview');
    expect(openingScreen('#divergences', true)).toBe('audit');
    expect(openingScreen('#divergences', false)).toBe('overview');
    expect(openingScreen('#audit', true)).toBe('audit');
    expect(openingScreen('#audit', false)).toBe('overview');
    expect(openingScreen('#sources', true)).toBe('sources');
    expect(openingScreen('#sources', false)).toBe('overview');
    expect(openingScreen('#settings', true)).toBe('settings');
    expect(openingScreen('#settings', false)).toBe('overview');
    expect(openingScreen('#admin', true)).toBe('admin');
    expect(openingScreen('#rights', true)).toBe('rights');
    expect(openingScreen('#admin', false)).toBe('overview');
    expect(openingScreen('#catalogue', true)).toBe('catalogue');
    expect(openingScreen('#catalogue', false)).toBe('overview');
    expect(openingScreen('#review', true)).toBe('overview');
    expect(openingScreen('', true)).toBe('overview');
    expect(openingScreen('#generate', false)).toBe('overview');
  });

  it('groups the entries standalone, the Overview first, marking the current screen', () => {
    const navigation = navigationEntries(named, 'generate', true);

    expect(navigation.home).toEqual({ screen: 'overview', text: 'tab overview', current: false, disabled: false, count: null });
    expect(navigation.groups).toEqual([{ key: 'portal', heading: 'nav portal',
      entries: [{ screen: 'catalogue', text: 'tab catalogue', current: false, disabled: false, count: null }] },
    { key: 'build', heading: 'nav build',
      entries: [{ screen: 'generate', text: 'tab generate', current: true, disabled: false, count: null },
        { screen: 'review', text: 'tab review', current: false, disabled: false, count: null },
        { screen: 'workflows', text: 'tab workflows', current: false, disabled: false, count: null }] },
      { key: 'check', heading: 'nav check',
        entries: [{ screen: 'audit', text: 'tab audit', current: false, disabled: false, count: null }] },
      { key: 'configure', heading: 'nav configure',
        entries: [{ screen: 'sources', text: 'tab sources', current: false, disabled: false, count: null },
          { screen: 'context', text: 'tab context', current: false, disabled: false, count: null },
          { screen: 'settings', text: 'tab settings', current: false, disabled: false, count: null }] },
      { key: 'administration', heading: 'nav administration',
        entries: [{ screen: 'admin', text: 'tab admin', current: false, disabled: false, count: null },
          { screen: 'rights', text: 'tab rights', current: false, disabled: false, count: null }] },
      { key: 'account', heading: 'nav account',
        entries: [{ screen: 'my-agents', text: 'tab my-agents', current: false, disabled: false, count: null }, { screen: 'tokens', text: 'tab tokens', current: false, disabled: false, count: null }, { screen: 'join', text: 'tab join', current: false, disabled: false, count: null }] }]);
  });

  it('lists the entries in one row inside a host page, without group headings', () => {
    const navigation = navigationEntries(named, 'overview', false);

    expect(navigation.groups).toEqual([{ key: 'all', heading: null,
      entries: [{ screen: 'generate', text: 'tab generate', current: false, disabled: false, count: null },
        { screen: 'review', text: 'tab review', current: false, disabled: false, count: null },
        { screen: 'workflows', text: 'tab workflows', current: false, disabled: false, count: null },
        { screen: 'audit', text: 'tab audit', current: false, disabled: false, count: null },
        { screen: 'sources', text: 'tab sources', current: false, disabled: false, count: null },
        { screen: 'context', text: 'tab context', current: false, disabled: false, count: null },
        { screen: 'settings', text: 'tab settings', current: false, disabled: false, count: null }] }]);
    expect(navigation.home.current).toBe(true);
  });

  it('marks the screens disabled and the figure of each', () => {
    const navigation = navigationEntries(named, 'overview', true, AVAILABLE_SCREENS, { review: true }, { review: 7 });

    expect(navigation.groups[1]?.entries.map(entry => [entry.screen, entry.disabled, entry.count]))
      .toEqual([['generate', false, null], ['review', true, 7], ['workflows', false, null]]);
    expect(navigation.groups[2]?.entries.map(entry => [entry.screen, entry.count])).toEqual([['audit', null]]);
    const counted = navigationEntries(named, 'overview', true, AVAILABLE_SCREENS, {}, { audit: 4 }).groups[2]?.entries;
    expect(counted?.map(entry => [entry.screen, entry.count])).toEqual([['audit', 4]]);
    expect(navigation.groups[3]?.entries.map(entry => entry.screen)).toEqual(['sources', 'context', 'settings']);
  });

  it('keeps the Administration screen and the catalogue out of the row inside a host page, and offers them grouped under their own heading', () => {
    const all = AVAILABLE_SCREENS;

    expect(navigationEntries(named, 'overview', false, all).groups[0]?.entries.map(entry => entry.screen)).toEqual(['generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings']);
    expect(navigationEntries(named, 'overview', true, all).groups.map(group => group.key)).toEqual(['portal', 'build', 'check', 'configure', 'administration', 'account']);
    expect(navigationEntries(named, 'catalogue', true, all).groups[0]?.entries.map(entry => [entry.screen, entry.current])).toEqual([['catalogue', true]]);
    expect(navigationEntries(named, 'admin', true, all).groups[4]?.entries.map(entry => [entry.screen, entry.current])).toEqual([['admin', true], ['rights', false]]);
  });
});

// The top bar of the portal (EP-001-S17, #668): its pages show its own entries, never the sidebar of the tooling screens.
describe('the pages of the portal and the entries of the top bar', () => {
  const portalLabel = (key: string) => ({ 'ui.tab.catalogue': 'Catalogue', 'ui.tab.changes': 'Changements', 'ui.tab.quality': 'Qualité', 'ui.tab.agents': 'Connecter un agent' } as Record<string, string>)[key] ?? key;

  it('holds the catalogue, the recent changes, the quality of the APIs and the page for agents, and no tooling screen', () => {
    expect(PORTAL_PAGES).toEqual(['catalogue', 'changes', 'quality', 'agents']);
    expect(portalPage('agents')).toBe(true);
    expect(portalPage('catalogue')).toBe(true);
    expect(portalPage('changes')).toBe(true);
    expect(portalPage('overview')).toBe(false);
    expect(portalPage('generate')).toBe(false);
  });

  it('offers « Catalogue », then « Changements » and « Qualité », the catalogue current on the catalogue', () => {
    expect(portalEntries(portalLabel, 'catalogue')).toEqual([
      { screen: 'catalogue', text: 'Catalogue', current: true },
      { screen: 'changes', text: 'Changements', current: false },
      { screen: 'quality', text: 'Qualité', current: false }
    ]);
  });

  it('offers the whole company the catalogue and the way to connect an agent, the one of the page open current', () => {
    expect(companyEntries(portalLabel, 'catalogue')).toEqual([
      { screen: 'catalogue', text: 'Catalogue', current: true },
      { screen: 'agents', text: 'Connecter un agent', current: false }
    ]);
    const currentOn = (screen: string) => companyEntries(portalLabel, screen).map(entry => entry.current);
    expect([currentOn('changes'), currentOn('agents'), currentOn('cli'), currentOn('audit')])
      .toEqual([[true, false], [false, true], [false, true], [false, false]]);
  });

  it('keeps the screen open for another team, but for one that holds the work of the team left', () => {
    expect(['audit', 'catalogue', 'settings', 'generate'].map(keptScreen)).toEqual(['audit', 'catalogue', 'settings', 'generate']);
    expect(['review', 'preview', 'onboarding'].map(keptScreen)).toEqual(['overview', 'overview', 'overview']);
  });

  it('marks « Changements » current on the recent changes', () => {
    expect(portalEntries(portalLabel, 'changes').map(entry => entry.current)).toEqual([false, true, false]);
  });

  it('opens the page for agents from a link, standalone only, and is no entry of the tooling navigation (EP-002-S03)', () => {
    expect(openingScreen('#agents', true)).toBe('agents');
    expect(openingScreen('#agents', false)).toBe('overview');
    const shown = navigationEntries(portalLabel, 'overview', true).groups.flatMap(group => group.entries.map(entry => entry.screen));
    expect(shown).not.toContain('agents');
  });

  it('opens the page of the command line from a link, standalone only (FR-501)', () => {
    expect(openingScreen('#cli', true)).toBe('cli');
    expect(openingScreen('#cli', false)).toBe('overview');
    expect(portalPage('cli')).toBe(true);
  });

  it('opens « Qualité » from a link, standalone only, current in the bar', () => {
    expect([openingScreen('#quality', true), openingScreen('#quality', false)]).toEqual(['quality', 'overview']);
    expect(portalEntries(portalLabel, 'quality').map(entry => entry.current)).toEqual([false, false, true]);
  });

  it('opens the recent changes from a link, standalone only, and is no entry of the tooling navigation', () => {
    expect(openingScreen('#changes', true)).toBe('changes');
    expect(openingScreen('#changes', false)).toBe('overview');
    const shown = navigationEntries(portalLabel, 'overview', true).groups.flatMap(group => group.entries.map(entry => entry.screen));
    expect(shown).not.toContain('changes');
  });
});
