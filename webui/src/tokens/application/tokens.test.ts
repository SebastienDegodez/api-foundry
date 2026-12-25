import { describe, expect, it } from 'vitest';
import type { PersonalToken } from '../../shared/kernel/foundry';
import { groupsReadText, tokenRows, tokenSpace } from './tokens';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const token = (changes: Partial<PersonalToken>): PersonalToken => ({ id: 't1', name: 'poste de Karim', space: 'checkout', permission: 'reading', expiresOn: '2027-02-11', expired: false, ...changes });
const spaces = [{ id: 'checkout', text: 'Équipe Checkout · checkout' }, { id: 'paiements', text: 'paiements' }];

describe('the tokens as the person reads them again', () => {
  it('writes the space by its name, what the token allows and its last day', () => {
    expect(tokenRows(label, { tokens: [token({})], groupsReadAt: null }, spaces)).toEqual([
      { id: 't1', name: 'poste de Karim', space: 'Équipe Checkout · checkout', permission: 'ui.tokens.permission.reading', lastDay: '2027-02-11' }]);
  });

  it('says that a token is expired, and keeps the identifier of a space the person left', () => {
    expect(tokenRows(label, { tokens: [token({ space: 'loyalty', expired: true })], groupsReadAt: null }, spaces)[0])
      .toMatchObject({ space: 'loyalty', lastDay: 'ui.tokens.expired 2027-02-11' });
  });

  it('says when the groups were last read, nothing before the first token', () => {
    expect(groupsReadText(label, { tokens: [], groupsReadAt: '2027-01-12T09:00:00Z' })).toMatch(/^ui\.tokens\.groupsReadAt 2027-01-1\d \d\d:\d\d$/);
    expect(groupsReadText(label, { tokens: [], groupsReadAt: null })).toBeNull();
  });
});

describe('the space of a new token', () => {
  it.each([
    ['paiements', 'checkout', 'paiements'],
    ['', 'paiements', 'paiements'],
    ['loyalty', undefined, 'checkout']
  ])('chosen %s, working in %s: %s', (chosen, working, expected) => {
    expect(tokenSpace(spaces, chosen, working)).toBe(expected);
  });

  it('is none for a person without a space', () => {
    expect(tokenSpace([], 'checkout', 'checkout')).toBe('');
  });
});
