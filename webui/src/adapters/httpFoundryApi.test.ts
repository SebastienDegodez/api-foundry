import { describe, expect, it } from 'vitest';
import { FoundryRefusal } from '../ports/FoundryApi';
import { httpFoundryApi } from './httpFoundryApi';
import { bearerToken } from './session';

type Call = { url: string; headers: Record<string, string> };

function fakeFetch(status: number, body: unknown, calls: Call[] = []): typeof fetch {
  return (async (url: string, init?: { headers: Record<string, string> }) => {
    calls.push({ url, headers: init?.headers ?? {} });
    return {
      ok: status >= 200 && status < 300,
      status,
      statusText: 'Conflict',
      json: async () => body
    };
  }) as unknown as typeof fetch;
}

describe('the HTTP adapter of Foundry', () => {
  it('asks each resource in the language of the person, with the bearer token of the session', async () => {
    const calls: Call[] = [];
    const api = httpFoundryApi({
      base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: fakeFetch(200, { entries: [] }, calls)
    });
    await api.messages();
    await api.decisions();
    await api.contractChanges();
    await api.microcksApis();
    await api.openProposals();
    await api.trafficCoverage();
    await api.proposalCoverage('a b/c');
    expect(calls.map(call => call.url)).toEqual(['http://foundry/api/messages', 'http://foundry/api/decisions',
      'http://foundry/api/contract-changes', 'http://foundry/api/microcks/apis', 'http://foundry/api/proposals/open', 'http://foundry/api/traffic/coverage',
      'http://foundry/api/proposals/a%20b%2Fc/coverage']);
    expect(calls[0]?.headers).toEqual({ Accept: 'application/json', 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
  });

  it('sends no authorization without a session', async () => {
    const calls: Call[] = [];
    await httpFoundryApi({ base: '', language: () => 'en', fetch: fakeFetch(200, {}, calls) }).messages();
    expect(calls[0]?.headers).toEqual({ Accept: 'application/json', 'Accept-Language': 'en' });
  });

  it('throws the refusal with its message, reason and parameters', async () => {
    const api = httpFoundryApi({ base: '', language: () => 'en',
      fetch: fakeFetch(409, { message: 'Nope', reason: 'proposal.closed', parameters: ['p1'] }) });
    const refusal = await api.decisions().catch((error: unknown) => error);
    expect(refusal).toBeInstanceOf(FoundryRefusal);
    expect(refusal).toMatchObject({ message: 'Nope', reason: 'proposal.closed', parameters: ['p1'] });
  });

  it('falls back to the status text when the body is not JSON', async () => {
    const broken = (async () => ({ ok: false, statusText: 'Bad Gateway', json: async () => { throw new Error('html'); } })) as unknown as typeof fetch;
    const refusal = await httpFoundryApi({ base: '', language: () => 'en', fetch: broken }).decisions().catch((e: unknown) => e);
    expect(refusal).toMatchObject({ message: 'Bad Gateway', parameters: [] });
  });
});

describe('the session of the person', () => {
  it('uses the token of the host function', async () => {
    expect(await bearerToken(() => 't', '')).toBe('t');
  });

  it('renews the token Microcks publishes, only inside Microcks', async () => {
    const renewed: number[] = [];
    const keycloak = { token: 'kc', updateToken: async (seconds: number) => { renewed.push(seconds); } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('kc');
    expect(renewed).toEqual([30]);
    expect(await bearerToken(undefined, '', { keycloak })).toBeNull();
  });

  it('keeps the token when Microcks cannot renew it', async () => {
    const keycloak = { token: 'old', updateToken: async () => { throw new Error('expired'); } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('old');
  });
});
