import { describe, expect, it } from 'vitest';
import { GROUPS, HOME, MOST_RESULTS, SCREENS, connections, current, linkedScreen, moved, searchResults }
  from './navigation.js';

const LABELS = {
  'ui.tab.overview': 'Vue d\'ensemble', 'ui.tab.generate': 'Générer', 'ui.tab.review': 'Revue',
  'ui.tab.workflows': 'Workflows', 'ui.tab.divergences': 'Contrat vs trafic', 'ui.tab.audit': 'Audit',
  'ui.tab.sources': 'Sources', 'ui.tab.context': 'Contexte', 'ui.tab.settings': 'Réglages',
  'ui.tab.admin': 'Fournisseurs d\'IA'
};
const label = key => LABELS[key] ?? key;

describe('the navigation of Foundry standalone (PRD §19, zones 1 and 2)', () => {
  it('opens on the Overview, then groups the screens as the mock-up does', () => {
    expect(HOME).toBe('overview');
    expect(GROUPS.map(group => group.key)).toEqual(['build', 'check', 'configure', 'administration']);
    expect(SCREENS).toEqual(['overview', 'generate', 'review', 'workflows', 'divergences', 'audit', 'sources',
      'context', 'settings', 'admin']);
  });

  it('opens the screen a link names, else the Overview', () => {
    expect(linkedScreen('#generate')).toBe('generate');
    expect(linkedScreen('#sources')).toBe('sources');
    expect(linkedScreen('#POST /orders nominal')).toBe('overview');
    expect(linkedScreen('')).toBe('overview');
    expect(linkedScreen(undefined)).toBe('overview');
  });

  it('marks the Review entry current on the review and on its preview', () => {
    expect(current('preview', 'review')).toBe(true);
    expect(current('review', 'review')).toBe(true);
    expect(current('preview', 'generate')).toBe(false);
    expect(current('audit', 'audit')).toBe(true);
  });

  it('finds the screens then the APIs holding every word typed, whatever their case and accents', () => {
    const apis = [{ name: 'Order API', version: '1.3' }, { name: 'Claims API', version: '0.9' }];

    expect(searchResults(label, 'generer', apis).map(result => result.text)).toEqual(['Générer']);
    expect(searchResults(label, 'api ORDER', apis)).toEqual([
      { kind: 'api', key: 'api Order API 1.3', api: apis[0], text: 'Order API 1.3' }]);
    expect(searchResults(label, 'au', apis).map(result => result.kind)).toEqual(['screen']);
    expect(searchResults(label, 'api', apis).map(result => result.text)).toEqual(['Order API 1.3', 'Claims API 0.9']);
    expect(searchResults(label, '  ', apis)).toEqual([]);
    expect(searchResults(label, 'payments', apis)).toEqual([]);
    expect(searchResults(label, 'audit', [], { audit: true })).toEqual([]);
    expect(searchResults(label, 'audit')).toEqual([{ kind: 'screen', key: 'screen audit', screen: 'audit',
      text: 'Audit' }]);
  });

  it('shows at most eight results', () => {
    const apis = Array.from({ length: 12 }, (_, index) => ({ name: `API ${index}`, version: '1' }));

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
