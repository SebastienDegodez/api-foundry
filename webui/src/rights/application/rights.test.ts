import { describe, expect, it } from 'vitest';
import type { SpaceRoles } from '../../shared/kernel/foundry';
import { holderRows, journalLines, permissionRows, shownSpace, typedHolder } from './rights';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join('|');
const payments: SpaceRoles = {
  space: 'payments-team',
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
    expect(holderRows(label, payments).map(row => [row.holder.name, row.kind, row.role, row.givenBy, row.team])).toEqual([
      ['payments-team', 'ui.rights.kind.group', 'contributor', 'ui.rights.atTheStart', true],
      ['karim@acme.example', 'ui.rights.kind.person', 'contributor', 'ui.rights.givenBy|Thomas|2026-12-23', false]
    ]);
  });
});

describe('the journal', () => {
  it('writes each decision with the role replaced, the new one, who and when', () => {
    expect(journalLines(label, payments)).toEqual([
      { key: '2', what: 'ui.rights.journal.line|karim@acme.example|ui.rights.role.reader|ui.rights.role.contributor', trace: 'ui.rights.givenBy|Thomas|2026-12-23' },
      { key: '1', what: 'ui.rights.journal.line|karim@acme.example|ui.rights.noRole|ui.rights.role.reader', trace: 'ui.rights.givenBy|Nadia|unread' }
    ]);
  });
});

describe('what each role allows', () => {
  it('lets a reader see and nothing else, and a contributor work', () => {
    expect(permissionRows(label).map(row => [row.key, ...row.allowed.map(cell => cell.yes)])).toEqual([
      ['see', true, true, true], ['work', false, true, true], ['context', false, true, true], ['share', false, true, true], ['manage', false, false, true]
    ]);
  });
});
