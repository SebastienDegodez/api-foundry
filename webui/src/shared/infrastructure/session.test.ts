import { describe, expect, it } from 'vitest';
import { authorization } from './session';

describe('authorization', () => {
  it('sends the token as a bearer when the host or the sign-in gives one', () => {
    expect(authorization('abc')).toEqual({ Authorization: 'Bearer abc' });
  });

  it("asks Foundry to read its session cookie, which signs a call in only with X-CSRF, when there is no token", () => {
    expect(authorization(null)).toEqual({ 'X-CSRF': '1' });
  });
});
