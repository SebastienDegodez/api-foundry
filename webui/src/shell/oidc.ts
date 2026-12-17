// OpenID Connect Authorization Code with PKCE (RFC 7636), written by hand with Web Crypto: no library. Pure helpers:
// the random source, the clock and fetch are given, so each is tested with fixed values.
export type Random = (bytes: Uint8Array<ArrayBuffer>) => Uint8Array<ArrayBuffer>;

export type OidcConfig = { authority: string; clientId: string; redirectUri: string; scope?: string };

export type ProviderMetadata = { authorization_endpoint: string; token_endpoint: string; end_session_endpoint?: string };

export type Tokens = { accessToken: string; refreshToken?: string; expiresAt: number };

const defaultRandom: Random = bytes => crypto.getRandomValues(bytes);

export function base64Url(bytes: Uint8Array): string {
  let binary = '';
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }
  const encoded = btoa(binary).replace(/\+/g, '-').replace(/\//g, '_');
  let end = encoded.length;
  while (end > 0 && encoded[end - 1] === '=') end -= 1;
  return encoded.slice(0, end);
}

// A random string of 43 characters for 32 bytes: the code verifier, the state.
export function randomString(random: Random = defaultRandom, size = 32): string {
  return base64Url(random(new Uint8Array(size)));
}

// The S256 challenge of a verifier: BASE64URL(SHA-256(verifier)).
export async function challengeOf(verifier: string, subtle: SubtleCrypto = crypto.subtle): Promise<string> {
  const digest = await subtle.digest('SHA-256', new TextEncoder().encode(verifier));
  return base64Url(new Uint8Array(digest));
}

export async function discover(authority: string, fetcher: typeof fetch = fetch): Promise<ProviderMetadata> {
  const response = await fetcher(`${authority.replace(/\/$/, '')}/.well-known/openid-configuration`);
  if (!response.ok) {
    throw new Error(`OIDC discovery failed: ${response.status}`);
  }
  return (await response.json()) as ProviderMetadata;
}

export function authorizeUrl(
  metadata: ProviderMetadata,
  config: OidcConfig,
  challenge: string,
  state: string
): string {
  const url = new URL(metadata.authorization_endpoint);
  url.search = new URLSearchParams({
    response_type: 'code',
    client_id: config.clientId,
    redirect_uri: config.redirectUri,
    scope: config.scope ?? 'openid',
    state,
    code_challenge: challenge,
    code_challenge_method: 'S256'
  }).toString();
  return url.toString();
}

type TokenResponse = { access_token: string; refresh_token?: string; expires_in?: number };

async function requestTokens(
  metadata: ProviderMetadata,
  form: Record<string, string>,
  fetcher: typeof fetch,
  now: () => number
): Promise<Tokens> {
  const response = await fetcher(metadata.token_endpoint, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded', Accept: 'application/json' },
    body: new URLSearchParams(form).toString()
  });
  if (!response.ok) {
    throw new Error(`Token endpoint refused: ${response.status}`);
  }
  const body = (await response.json()) as TokenResponse;
  return {
    accessToken: body.access_token,
    ...(body.refresh_token ? { refreshToken: body.refresh_token } : {}),
    expiresAt: now() + (body.expires_in ?? 300) * 1000
  };
}

export function exchangeCode(
  metadata: ProviderMetadata,
  config: OidcConfig,
  code: string,
  verifier: string,
  fetcher: typeof fetch = fetch,
  now: () => number = Date.now
): Promise<Tokens> {
  return requestTokens(metadata, {
    grant_type: 'authorization_code',
    code,
    redirect_uri: config.redirectUri,
    client_id: config.clientId,
    code_verifier: verifier
  }, fetcher, now);
}

// A refresh token that the provider does not renew stays valid: the old one is kept.
export async function refreshTokens(
  metadata: ProviderMetadata,
  config: OidcConfig,
  refreshToken: string,
  fetcher: typeof fetch = fetch,
  now: () => number = Date.now
): Promise<Tokens> {
  const tokens = await requestTokens(metadata, {
    grant_type: 'refresh_token', refresh_token: refreshToken, client_id: config.clientId
  }, fetcher, now);
  return { ...tokens, refreshToken: tokens.refreshToken ?? refreshToken };
}

// The provider's end-session address (RFC: OpenID RP-Initiated Logout), which returns to `returnTo` once the provider's own session ends.
export function logoutUrl(metadata: ProviderMetadata, config: OidcConfig, returnTo: string): string | null {
  if (!metadata.end_session_endpoint) {
    return null;
  }
  const url = new URL(metadata.end_session_endpoint);
  url.search = new URLSearchParams({ client_id: config.clientId, post_logout_redirect_uri: returnTo }).toString();
  return url.toString();
}
