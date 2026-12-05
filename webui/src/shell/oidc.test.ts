import { describe, expect, it } from 'vitest';
import {
  authorizeUrl, base64Url, challengeOf, discover, exchangeCode, randomString, refreshTokens, type ProviderMetadata
} from './oidc';

const metadata: ProviderMetadata = {
  authorization_endpoint: 'https://sso.example/auth', token_endpoint: 'https://sso.example/token'
};
const config = { authority: 'https://sso.example', clientId: 'microcks-foundry', redirectUri: 'https://foundry.example/' };
const fixed = (bytes: Uint8Array) => bytes.map((_, index) => index);

type Sent = { url: string; body: URLSearchParams; headers: Record<string, string> };

function tokenEndpoint(status: number, body: unknown, sent: Sent[] = []): typeof fetch {
  return (async (url: string, init: { body: string; headers: Record<string, string> }) => {
    sent.push({ url, body: new URLSearchParams(init.body), headers: init.headers });
    return { ok: status === 200, status, json: async () => body };
  }) as unknown as typeof fetch;
}

describe('PKCE helpers', () => {
  it('writes bytes as base64url, without padding', () => {
    expect(base64Url(new Uint8Array([251, 255, 254]))).toBe('-__-');
    expect(base64Url(new Uint8Array([1]))).toBe('AQ');
  });

  it('draws a verifier of 43 characters from the random source', () => {
    const verifier = randomString(fixed);
    expect(verifier).toHaveLength(43);
    expect(verifier).toBe(base64Url(new Uint8Array(Array.from({ length: 32 }, (_, index) => index))));
  });

  it('computes the S256 challenge of the RFC 7636 example', async () => {
    expect(await challengeOf('dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk'))
      .toBe('E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM');
  });

  it('builds the authorization URL with the S256 challenge and the state', () => {
    const url = new URL(authorizeUrl(metadata, config, 'chal', 'st'));
    expect(url.origin + url.pathname).toBe('https://sso.example/auth');
    expect(Object.fromEntries(url.searchParams)).toEqual({
      response_type: 'code', client_id: 'microcks-foundry', redirect_uri: 'https://foundry.example/', scope: 'openid',
      state: 'st', code_challenge: 'chal', code_challenge_method: 'S256'
    });
  });

  it('reads the provider metadata from its well-known document', async () => {
    const asked: string[] = [];
    const fetcher = (async (url: string) => {
      asked.push(url);
      return { ok: true, json: async () => metadata };
    }) as unknown as typeof fetch;
    expect(await discover('https://sso.example/', fetcher)).toEqual(metadata);
    expect(asked).toEqual(['https://sso.example/.well-known/openid-configuration']);
  });
});

describe('token endpoint', () => {
  it('exchanges the code with the verifier', async () => {
    const sent: Sent[] = [];
    const tokens = await exchangeCode(metadata, config, 'the-code', 'the-verifier',
      tokenEndpoint(200, { access_token: 'a', refresh_token: 'r', expires_in: 60 }, sent), () => 1000);
    expect(tokens).toEqual({ accessToken: 'a', refreshToken: 'r', expiresAt: 61000 });
    expect(sent[0]?.url).toBe('https://sso.example/token');
    expect(Object.fromEntries(sent[0]?.body ?? [])).toEqual({
      grant_type: 'authorization_code', code: 'the-code', redirect_uri: 'https://foundry.example/',
      client_id: 'microcks-foundry', code_verifier: 'the-verifier'
    });
  });

  it('refuses when the endpoint refuses', async () => {
    await expect(exchangeCode(metadata, config, 'c', 'v', tokenEndpoint(400, {}))).rejects.toThrow('400');
  });

  it('refreshes, and keeps the refresh token the provider does not renew', async () => {
    const sent: Sent[] = [];
    const tokens = await refreshTokens(metadata, config, 'old',
      tokenEndpoint(200, { access_token: 'b', expires_in: 10 }, sent), () => 0);
    expect(tokens).toEqual({ accessToken: 'b', refreshToken: 'old', expiresAt: 10000 });
    expect(Object.fromEntries(sent[0]?.body ?? [])).toEqual({
      grant_type: 'refresh_token', refresh_token: 'old', client_id: 'microcks-foundry'
    });
  });
});
