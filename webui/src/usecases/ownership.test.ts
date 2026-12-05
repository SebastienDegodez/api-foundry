// Ported from foundry-app/src/main/webui/src/lib/ownership.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { ALL, COMMON, MINE, filtered, filters, ownership } from './ownership';
import { labelOf } from './labels';

const labels = {
  'ui.ownership.mine': "My APIs",
  'ui.ownership.common': 'Common APIs',
  'ui.ownership.all': 'All APIs',
  'ui.ownership.label': 'Label {0}',
  'ui.ownership.belongsTo': 'belongs to {0}',
  'ui.ownership.belongsToOf': '{0} belongs to the team {1}: only its team changes it',
  'ui.ownership.commonChip': 'common API',
  'ui.ownership.commonWarning': '{0} is a common API',
  'ui.ownership.unknownChip': 'owner unknown',
  'ui.ownership.unknownWarning': '{0} has no known owner'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const order = { name: 'Order API', version: '1.3', owners: ['payments-team'], common: false, mine: true,
  changeable: true, labels: ['domain=orders'] };
const shipping = { name: 'Shipping API', version: '1.0', owners: ['shipping-team'], common: false, mine: false,
  changeable: false, labels: ['domain=orders', 'status=GA'] };
const payment = { name: 'Payment API', version: '2.1', owners: [], common: true, mine: false, changeable: true,
  labels: [] };
const apis = [order, shipping, payment];

describe('the API ownership filters', () => {
  it("offers my APIs first, then the common ones, all, and each label", () => {
    expect(filters(label, apis).map((filter) => [filter.value, filter.text])).toEqual([
      [MINE, "My APIs"], [COMMON, 'Common APIs'], [ALL, 'All APIs'],
      ['label:domain=orders', 'Label domain=orders'], ['label:status=GA', 'Label status=GA']]);
  });

  it('keeps the APIs each filter names', () => {
    expect(filtered(apis, MINE)).toEqual([order, payment]);
    expect(filtered(apis, COMMON)).toEqual([payment]);
    expect(filtered(apis, ALL)).toEqual(apis);
    expect(filtered(apis, 'label:domain=orders')).toEqual([order, shipping]);
    expect(filtered(apis, 'label:status=GA')).toEqual([shipping]);
  });

  it('reads a traffic candidate, which says only whether the team may change it', () => {
    const candidate = { apiName: 'Order API', apiVersion: '1.3', owners: ['payments-team'], common: false,
      changeable: true };
    expect(filtered([candidate], MINE)).toEqual([candidate]);
  });
});

describe('the ownership of one API', () => {
  it('says nothing of the team’s own API', () => {
    expect(ownership(label, order).kind).toBe('own');
  });

  it('warns that a common API is common', () => {
    expect(ownership(label, payment)).toEqual({ kind: 'common', chip: 'common API',
      title: 'Payment API 2.1 is a common API' });
  });

  it("names the team another team's API belongs to", () => {
    expect(ownership(label, shipping)).toEqual({ kind: 'other', chip: 'belongs to shipping-team',
      title: 'Shipping API 1.0 belongs to the team shipping-team: only its team changes it' });
  });
});

describe('an API whose owner is unknown', () => {
  const orphan = { name: 'Orphan API', version: '1.0', owners: [], common: false, mine: false, changeable: false,
    labels: [] };

  it('says its owner is unknown and keeps it out of my APIs and the common ones', () => {
    expect(ownership(label, orphan)).toEqual({ kind: 'unknown', chip: 'owner unknown',
      title: 'Orphan API 1.0 has no known owner' });
    expect(filtered([orphan], MINE)).toEqual([]);
    expect(filtered([orphan], COMMON)).toEqual([]);
    expect(filtered([orphan], ALL)).toEqual([orphan]);
  });
});
