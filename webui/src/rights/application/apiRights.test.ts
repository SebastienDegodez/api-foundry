import { describe, expect, it } from 'vitest';
import { apiRightRows, lostRights, shownApi } from './apiRights';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const thomas = { person: 'Thomas', at: '2026-12-23T10:00:00Z' };
const ines = { kind: 'person', name: 'ines@acme.example' } as const;

describe('the API shown', () => {
  it.each([[['a', 'b'], 'b', 'b'], [['a', 'b'], 'gone', 'a'], [[], 'a', '']])('is the one chosen when the space owns it, else its first (%s, %s)', (apis, chosen, shown) =>
    expect(shownApi(apis, chosen)).toBe(shown));
});

describe('who has a right on an API', () => {
  it('offers to withdraw an exception that gives no more than the role', () => {
    const [row] = apiRightRows(label, { space: 's', api: 'a', rights: [{ ...ines, role: 'administrator', right: 'manage', given: null }] }, [{ ...ines, api: 'a', right: 'manage', ...thomas }]);
    expect(row).toMatchObject({ exceptional: false, why: 'ui.rights.why.role', given: true, withoutRole: false });
  });
  it('does not take the exception on another API for one on this one', () => {
    const [row] = apiRightRows(label, { space: 's', api: 'a', rights: [{ ...ines, role: 'reader', right: 'read', given: null }] }, [{ ...ines, api: 'b', right: 'manage', ...thomas }]);
    expect(row?.given).toBe(false);
  });
});

describe('an exception on an API that left the space', () => {
  it('is the only one listed apart', () => {
    const given = ['a', 'gone'].map(api => ({ ...ines, api, right: 'modify' as const, ...thomas }));
    expect(lostRights(label, { space: 's', apis: ['a'], given, decisions: [] }).map(({ api, what }) => [api, what]))
      .toEqual([['gone', 'ui.rights.lost.line|ines@acme.example|ui.rights.exception|gone|ui.rights.right.modify']]);
  });
});
