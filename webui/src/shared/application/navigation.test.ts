import { describe, expect, it } from 'vitest';
import { companyEntries, connections, HOME, hostEntries, keptScreen, LANDING, linkedChanges, linkedScreen, menuEntries, MOST_RESULTS, moved, openingScreen,
  portalPage, screenTabs, searchResults } from './navigation';

const LABELS = {
  'ui.tab.overview': 'Vue d\'ensemble', 'ui.tab.generate': 'Générer', 'ui.tab.review': 'Revue',
  'ui.tab.workflows': 'Workflows', 'ui.tab.audit': 'Qualité', 'ui.tab.audit.also': 'Audit,Contrat vs trafic',
  'ui.tab.sources': 'Sources', 'ui.tab.context': 'Contexte', 'ui.tab.settings': 'Réglages',
  'ui.tab.admin': 'Fournisseurs d\'IA'
};
const label = (key: string) => (LABELS as Record<string, string>)[key] ?? key;

describe('the navigation of Foundry standalone (PRD §19, zones 1 and 2)', () => {
  it('opens the screen a link names, else the catalogue, where everybody arrives', () => {
    expect([HOME, LANDING]).toEqual(['overview', 'catalogue']);
    expect(['#generate', '#sources', '#context', '#settings', '#rights', '#overview'].map(hash => linkedScreen(hash))).toEqual(['generate', 'sources', 'context', 'settings', 'rights', 'overview']);
    expect(['#POST /orders nominal', '', undefined, '#review'].map(hash => linkedScreen(hash))).toEqual(['catalogue', 'catalogue', 'catalogue', 'catalogue']);
  });

  it('leads the links of the screens gone to the one that took them over', () => {
    expect(['#divergences', '#quality'].map(hash => linkedScreen(hash))).toEqual(['audit', 'catalogue']);
  });

  it('opens on the Administration for who administers the instance and belongs to no team, unless a link names another screen', () => {
    expect(['', '#review', '#catalogue'].map(hash => openingScreen(hash, true, true))).toEqual(['admin', 'admin', 'catalogue']);
    expect(openingScreen('', false, true)).toBe('overview');
  });

  it('opens inside Microcks on the Overview, whatever the link', () => {
    expect([openingScreen('#changes', true), openingScreen('#changes', false), openingScreen('', true), openingScreen('', false)])
      .toEqual(['changes', 'overview', 'catalogue', 'overview']);
  });

  it('opens the « Changements » page of the API a link names, standalone only', () => {
    expect(linkedChanges('#changes/acme-payments', true)).toBe('acme-payments');
    expect(linkedChanges('#changes/Order%20API%2F2', true)).toBe('Order API/2');
    expect(linkedChanges('#changes/acme-payments', false)).toBeNull();
    expect(linkedChanges('#changes', true)).toBeNull();
    expect(linkedChanges('#changes/%', true)).toBeNull();
    expect(linkedChanges(undefined, true)).toBeNull();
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
describe('the menu of a team', () => {
  const named = (key: string) => key.replace('ui.tab.', 'tab ').replace('ui.nav.', 'nav ');
  const member = { member: true, administers: false };
  const written = (entries: { screen: string; text: string }[]) => entries.map(({ screen, text }) => `${screen}: ${text}`);

  it('holds five entries, and the Administration for who administers the instance alone', () => {
    const five = ['overview: tab overview', 'audit: tab audit', 'generate: nav examples', 'workflows: tab workflows', 'settings: tab settings'];
    expect(written(menuEntries(named, 'catalogue', member))).toEqual(five);
    expect(written(menuEntries(named, 'catalogue', { member: true, administers: true }))).toEqual([...five, 'admin: nav administration']);
    expect(written(menuEntries(named, 'catalogue', { member: false, administers: true }))).toEqual(['admin: nav administration']);
    expect(menuEntries(named, 'catalogue', { member: false, administers: false })).toEqual([]);
  });

  it('marks the entry that gathers the screen open, none on a page of the company or of the person', () => {
    const currentOn = (screen: string) => menuEntries(named, screen, member).filter(entry => entry.current).map(entry => entry.screen);
    expect(['generate', 'review', 'preview', 'sources', 'context', 'settings', 'rights', 'audit'].map(currentOn))
      .toEqual([['generate'], ['generate'], ['generate'], ['settings'], ['settings'], ['settings'], ['settings'], ['audit']]);
    expect(['catalogue', 'changes', 'agents', 'tokens'].flatMap(currentOn)).toEqual([]);
  });

  it('shows beside an entry the figure of the screens it gathers, and lets it open even when one of them cannot', () => {
    const entries = menuEntries(named, 'overview', member, { disabled: { review: true }, counts: { review: 7, audit: 0 } });
    expect(entries.map(({ screen, count, disabled }) => [screen, count, disabled]))
      .toEqual([['overview', null, false], ['audit', 0, false], ['generate', 7, false], ['workflows', null, false], ['settings', null, false]]);
  });

  it('gives the screens gathered as tabs, the one open current, a screen that cannot open yet disabled', () => {
    expect(screenTabs(named, 'preview', { disabled: { review: true }, counts: { review: 7 } })).toEqual({ name: 'nav examples', tabs: [
      { screen: 'generate', text: 'tab generate', current: false, disabled: false, count: null },
      { screen: 'review', text: 'tab review', current: true, disabled: true, count: 7 }] });
    const settings = screenTabs(named, 'context');
    expect([settings?.name, written(settings?.tabs ?? [])]).toEqual(['tab settings', ['settings: nav first.settings', 'sources: tab sources', 'context: tab context', 'rights: tab rights']]);
    expect(written(screenTabs(named, 'changes')?.tabs ?? [])).toEqual(['catalogue: nav first.catalogue', 'changes: tab changes']);
    expect(['overview', 'audit', 'workflows', 'admin', 'agents', 'tokens'].map(screen => screenTabs(named, screen))).toEqual([null, null, null, null, null, null]);
  });

  it('is one row of its screens inside a host page, without the pages of standalone Foundry', () => {
    const row = hostEntries(named, 'preview', { disabled: { workflows: true }, counts: { audit: 4 } });
    expect(row.map(entry => entry.screen)).toEqual(['overview', 'generate', 'review', 'workflows', 'audit', 'sources', 'context', 'settings']);
    expect(row.filter(entry => entry.current || entry.disabled || entry.count !== null).map(entry => entry.screen)).toEqual(['review', 'workflows', 'audit']);
  });
});

describe('the pages of the whole company', () => {
  const portalLabel = (key: string) => ({ 'ui.tab.catalogue': 'Catalogue', 'ui.tab.agents': 'Connecter un agent' } as Record<string, string>)[key] ?? key;

  it('are the catalogue, the recent changes, the page for agents and the one of the command line', () => {
    expect(['catalogue', 'changes', 'agents', 'cli', 'overview', 'generate'].map(portalPage)).toEqual([true, true, true, true, false, false]);
  });

  it('offers the whole company the catalogue and the way to connect an agent, the one of the page open current', () => {
    expect(companyEntries(portalLabel, 'catalogue')).toEqual([
      { screen: 'catalogue', text: 'Catalogue', current: true, disabled: false, count: null },
      { screen: 'agents', text: 'Connecter un agent', current: false, disabled: false, count: null }
    ]);
    const currentOn = (screen: string) => companyEntries(portalLabel, screen).map(entry => entry.current);
    expect([currentOn('changes'), currentOn('agents'), currentOn('cli'), currentOn('audit')])
      .toEqual([[true, false], [false, true], [false, true], [false, false]]);
  });

  it('keeps the screen open for another team, but for one that holds the work of the team left', () => {
    expect(['audit', 'catalogue', 'settings', 'generate'].map(keptScreen)).toEqual(['audit', 'catalogue', 'settings', 'generate']);
    expect(['review', 'preview', 'onboarding'].map(keptScreen)).toEqual(['overview', 'overview', 'overview']);
  });
});
