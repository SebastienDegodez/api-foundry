import type { Session } from '../adapters/session';
import {
  authorizeUrl, challengeOf, discover, exchangeCode, randomString, refreshTokens,
  type OidcConfig, type ProviderMetadata, type Tokens
} from './oidc';

// The OIDC configuration of the page: <meta name="foundry-oidc-authority"> and <meta name="foundry-oidc-client-id">
// (default client microcks-foundry). Without an authority there is no login: Foundry's cookie session applies.
export function oidcConfigOf(document: Document, redirectUri: string): OidcConfig | null {
  const meta = (name: string) => document.querySelector<HTMLMetaElement>(`meta[name="${name}"]`)?.content.trim() ?? '';
  const authority = meta('foundry-oidc-authority');
  if (!authority) {
    return null;
  }
  return { authority, clientId: meta('foundry-oidc-client-id') || 'microcks-foundry', redirectUri };
}

const TOKENS = 'foundry.oidc.tokens';
const PENDING = 'foundry.oidc.pending';
const EXPIRY_MARGIN_MS = 30_000;

export type LoginDeps = {
  storage: Storage;
  fetch: typeof fetch;
  now: () => number;
  redirect: (url: string) => void;
};

// The login of the standalone shell. `session()` is the element's session function: it gives the access token, renewed
// with the refresh token when about to expire, or sends the person to sign in.
export function createLogin(config: OidcConfig, deps: LoginDeps) {
  let metadata: Promise<ProviderMetadata> | undefined;
  const provider = () => (metadata ??= discover(config.authority, deps.fetch));

  const stored = (): Tokens | null => {
    try {
      return JSON.parse(deps.storage.getItem(TOKENS) ?? 'null') as Tokens | null;
    } catch {
      return null;
    }
  };
  const store = (tokens: Tokens) => deps.storage.setItem(TOKENS, JSON.stringify(tokens));

  async function signIn(): Promise<void> {
    const verifier = randomString();
    const state = randomString();
    deps.storage.setItem(PENDING, JSON.stringify({ verifier, state }));
    deps.redirect(authorizeUrl(await provider(), config, await challengeOf(verifier), state));
  }

  // On return from the provider (?code=...&state=...): checks the state, exchanges the code. True when handled.
  async function complete(search: string): Promise<boolean> {
    const parameters = new URLSearchParams(search);
    const code = parameters.get('code');
    if (!code) {
      return false;
    }
    const pending = JSON.parse(deps.storage.getItem(PENDING) ?? 'null') as { verifier: string; state: string } | null;
    deps.storage.removeItem(PENDING);
    if (!pending || pending.state !== parameters.get('state')) {
      throw new Error('OIDC state mismatch');
    }
    store(await exchangeCode(await provider(), config, code, pending.verifier, deps.fetch, deps.now));
    return true;
  }

  const session: Session = async () => {
    let tokens = stored();
    if (!tokens) {
      await signIn();
      return null;
    }
    if (tokens.expiresAt - EXPIRY_MARGIN_MS <= deps.now()) {
      if (!tokens.refreshToken) {
        await signIn();
        return null;
      }
      try {
        tokens = await refreshTokens(await provider(), config, tokens.refreshToken, deps.fetch, deps.now);
        store(tokens);
      } catch {
        await signIn();
        return null;
      }
    }
    return tokens.accessToken;
  };

  return { signIn, complete, session, signedIn: () => stored() !== null };
}
