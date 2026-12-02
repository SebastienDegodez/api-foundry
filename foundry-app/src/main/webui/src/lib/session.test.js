import { describe, expect, it } from 'vitest';
import { authorization, bearerToken } from './session.js';

describe('the session the element sends (PRD H12)', () => {
  it('takes the token the host gives through the session property', async () => {
    expect(await bearerToken(async () => 'from-the-host', 'microcks', {})).toBe('from-the-host');
  });

  it('takes Microcks\' keycloak-js token inside Microcks, renewed first', async () => {
    const keycloak = { token: 'old', updateToken: async seconds => { keycloak.token = `renewed for ${seconds}`; } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('renewed for 30');
  });

  it('keeps the token it has when Microcks cannot renew it', async () => {
    const keycloak = { token: 'current', updateToken: async () => { throw new Error('expired'); } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('current');
  });

  it('reads no global session outside Microcks', async () => {
    expect(await bearerToken(undefined, undefined, { keycloak: { token: 'other page' } })).toBeNull();
  });

  it('sends nothing without a session: the stand-alone cookie applies', async () => {
    expect(await bearerToken(undefined, 'microcks', {})).toBeNull();
    expect(authorization(null)).toEqual({});
    expect(authorization('abc')).toEqual({ Authorization: 'Bearer abc' });
  });
});
