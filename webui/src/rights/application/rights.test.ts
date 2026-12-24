import { describe, expect, it } from 'vitest';
import type { SpaceRoles } from '../../shared/kernel/foundry';
import { holderRows, journalLines, permissionRows, shownSpace, typedHolder } from './rights';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const payments: SpaceRoles = {
  space: 'payments-team',
  manageable: true,
  roles: [{ kind: 'group', name: 'payments-team', role: 'contributor' }, { kind: 'person', name: 'karim@acme.example', role: 'contributor' }],
  decisions: [
    { person: 'Thomas', at: '2026-12-23T10:00:00Z', kind: 'person', name: 'karim@acme.example', from: 'reader', to: 'contributor' },
    { person: 'Nadia', at: 'unread', kind: 'person', name: 'karim@acme.example', from: null, to: 'reader' }
  ]
};

describe('the space shown', () => {
  const spaces = ['checkout-team', 'payments-team'];
  it.each([
    ['payments-team', 'checkout-team', 'payments-team'],
    ['', 'payments-team', 'payments-team'],
    ['gone-team', 'unknown-team', 'checkout-team']
  ])('is the one chosen, else the one the person works in, else the first (%s, %s)', (chosen, working, shown) => {
    expect(shownSpace(spaces, chosen, working)).toBe(shown);
  });
  it('is none without a space', () => expect(shownSpace([], '', 'payments-team')).toBe(''));
});

describe('who is named', () => {
  it.each([[' karim@acme.example ', 'person', 'karim@acme.example'], ['GRP-SEC-AUDIT', 'group', 'GRP-SEC-AUDIT'], ['acme/audit team', 'group', 'acme/audit team'], ['karim @acme.example', 'person', 'karim @acme.example']])(
    '« %s » is a %s', (text, kind, name) => expect(typedHolder(text)).toEqual({ kind, name }));
});

describe('who has a role', () => {
  it('is given by who decided last, and the team has its role from the start', () => {
    expect(holderRows(label, payments, [{ kind: 'person', name: 'karim@acme.example', api: 'acme-payments', right: 'manage', person: 'Thomas', at: '2026-12-23T10:00:00Z' }])
      .map(row => [row.holder.name, row.kind, row.role, row.givenBy, row.team, row.exceptions])).toEqual([
      ['payments-team', 'ui.rights.kind.group', 'contributor', 'ui.rights.atTheStart', true, []],
      ['karim@acme.example', 'ui.rights.kind.person', 'contributor', 'ui.rights.givenBy|Thomas|2026-12-23', false, ['ui.rights.exception|acme-payments|ui.rights.right.manage']]
    ]);
  });
});

describe('the journal', () => {
  it('writes each decision with the role replaced, the new one, who and when', () => {
    expect(journalLines(label, payments, [])).toEqual([
      { key: 'role 2', what: 'ui.rights.journal.line|karim@acme.example|ui.rights.role.reader|ui.rights.role.contributor', trace: 'ui.rights.givenBy|Thomas|2026-12-23' },
      { key: 'role 1', what: 'ui.rights.journal.line|karim@acme.example|ui.rights.noRole|ui.rights.role.reader', trace: 'ui.rights.givenBy|Nadia|unread' }
    ]);
  });
});

describe('the journal of the roles and of the exceptions', () => {
  const role = { person: 'Thomas', kind: 'person', name: 'k', from: null, to: 'reader' } as const;
  const right = { person: 'Thomas', kind: 'person', name: 'k', api: 'acme-payments', from: null, to: 'manage' } as const;
  it.each([
    [['04', '01'], ['03', '02'], ['role 2', 'right 2', 'right 1', 'role 1']],
    [['02'], ['03', '01'], ['right 2', 'role 1', 'right 1']],
    [[], ['01'], ['right 1']],
    // At the same time, the role comes first.
    [['01'], ['01'], ['role 1', 'right 1']]
  ])('are one list, the most recent first (%s, %s)', (roles, rights, keys) => {
    const at = (day: string) => `2026-12-${day}T10:00:00Z`;
    const lines = journalLines(label, { space: 's', manageable: true, roles: [], decisions: roles.map(day => ({ ...role, at: at(day) })) }, rights.map(day => ({ ...right, at: at(day) })));
    expect(lines.map(line => line.key)).toEqual(keys);
    expect(lines.find(line => line.key === 'right 1')?.what).toBe('ui.rights.journal.line|ui.rights.journal.onApi|k|acme-payments|ui.rights.noRole|ui.rights.right.manage');
  });
});

describe('what each role allows', () => {
  it('lets a reader see and nothing else, and a contributor work', () => {
    expect(permissionRows(label).map(row => [row.key, ...row.allowed.map(cell => cell.yes)])).toEqual([
      ['see', true, true, true], ['work', false, true, true], ['traffic', false, true, true], ['context', false, true, true], ['share', false, true, true], ['settings', false, false, true], ['manage', false, false, true],
      ['partners', false, false, true],
      ['members', false, false, true]
    ]);
  });
});
