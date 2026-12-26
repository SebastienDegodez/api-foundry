import { describe, expect, it } from 'vitest';
import { durationsUpTo, groupsReadText, tokenDays, tokenSpace } from './tokens';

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
    expect(tokenDays(chosen, longest)).toBe(expected);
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
