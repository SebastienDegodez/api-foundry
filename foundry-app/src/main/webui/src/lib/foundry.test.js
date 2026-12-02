import { afterEach, describe, expect, it, vi } from 'vitest';
import { foundry } from './foundry.js';

describe('the calls to Foundry', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('carry the host\'s session as a bearer token and the person\'s language', async () => {
    const fetch = vi.fn(async () => ({ ok: true, json: async () => ({}) }));
    vi.stubGlobal('fetch', fetch);
    await foundry('https://foundry.test', () => 'fr', async () => 'token-of-claire').ask('/api/team-space');
    expect(fetch).toHaveBeenCalledWith('https://foundry.test/api/team-space', {
      headers: { Accept: 'application/json', 'Accept-Language': 'fr', Authorization: 'Bearer token-of-claire' }
    });
  });

  it('carry no Authorization header stand-alone', async () => {
    const fetch = vi.fn(async () => ({ ok: true, json: async () => ({}) }));
    vi.stubGlobal('fetch', fetch);
    await foundry('', () => 'en').ask('/api/messages');
    expect(fetch.mock.calls[0][1].headers).toEqual({ Accept: 'application/json', 'Accept-Language': 'en' });
  });
});
