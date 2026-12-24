import { afterEach, describe, expect, it } from 'vitest';
import { keepSpace, keptSpace } from './keptSpace';

afterEach(() => window.localStorage.clear());

describe('the team space kept in the browser', () => {
  it('is the last one chosen, none before', () => {
    expect(keptSpace()).toBeNull();
    keepSpace('checkout-team');
    expect(keptSpace()).toBe('checkout-team');
  });

  it('is none, without failing, where the browser refuses its storage', () => {
    const refused = () => { throw new Error('denied'); };
    expect(keptSpace(refused)).toBeNull();
    expect(() => keepSpace('checkout-team', refused)).not.toThrow();
  });
});
