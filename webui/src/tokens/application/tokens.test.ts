import { describe, expect, it } from 'vitest';
import type { TokenPermission } from '../../shared/kernel/foundry';
import { durationsUpTo, groupsReadText, longestFor, permissionsFor, tokenDays, tokenSpace } from './tokens';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const spaces = [{ id: 'checkout', text: 'Équipe Checkout · checkout' }, { id: 'paiements', text: 'paiements' }];

describe('the tokens as the person reads them again', () => {
  it('says when the groups were last read, nothing before the first token', () => {
    expect(groupsReadText(label, { groupsReadAt: '2027-01-12T09:00:00Z' })).toMatch(/^ui\.tokens\.groupsReadAt 2027-01-1\d \d\d:\d\d$/);
    expect(groupsReadText(label, { groupsReadAt: null })).toBeNull();
  });
});

describe('the days of a new token (A6.2)', () => {
  it.each([[90, [7, 30, 60, 90]], [60, [7, 30, 60]], [45, [7, 30, 45]], [3, [3]]])('offers up to %i days', (longest, offered) => {
    expect(durationsUpTo(longest)).toEqual(offered);
  });

  it.each([
    [null, 90, 30],
    [null, 7, 7],
    [60, 90, 60],
    [60, 45, 30],
    [90, 14, 14]
  ])('chosen %s under %i days: %i', (chosen, longest, expected) => {
    expect(tokenDays(chosen, longest, 'reading')).toBe(expected);
  });

  it.each([
    [null, 30, 7],
    [30, 30, 30],
    [null, 3, 3]
  ])('that administers a space, chosen %s under %i days: %i', (chosen, longest, expected) => {
    expect(tokenDays(chosen, longest, 'administration')).toBe(expected);
  });

  it.each([['proposal', 90, 90], ['administration', 90, 30], ['administration', 10, 10]] as const)('%s under %i days lasts %i at most', (permission, longestDays, expected) => {
    expect(longestFor(permission, { longestDays })).toBe(expected);
  });
});

describe('the permissions of a new token (A6.1)', () => {
  const policy = { permissions: ['reading', 'administration'] as TokenPermission[] };

  it('are the administration of a space for who administers it alone', () => {
    expect(permissionsFor(policy, { id: 'checkout', text: 'checkout', administered: true })).toEqual(['reading', 'administration']);
    expect(permissionsFor(policy, { id: 'checkout', text: 'checkout', administered: false })).toEqual(['reading']);
    expect(permissionsFor(policy, undefined)).toEqual(['reading']);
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
