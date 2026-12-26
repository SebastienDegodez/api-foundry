import { describe, expect, it } from 'vitest';
import { groupsReadText, tokenSpace } from './tokens';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const spaces = [{ id: 'checkout', text: 'Équipe Checkout · checkout' }, { id: 'paiements', text: 'paiements' }];

describe('the tokens as the person reads them again', () => {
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
