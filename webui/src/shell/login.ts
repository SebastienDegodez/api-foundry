import type { Session } from '../shared/infrastructure/session';
import {
  authorizeUrl, challengeOf, discover, exchangeCode, logoutUrl, randomString, refreshTokens,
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
  // The query string of the page when the sign-in starts (« ?proposal=<id> » of a review link), given back on return.
  search?: (() => string) | undefined;
  // The hash of the page when the sign-in starts (« #sources », « #generate »), given back on return.
  hash?: (() => string) | undefined;
};

// The query string without the parts the provider adds on its return.
export function withoutReturnParameters(search: string): string {
  const parameters = new URLSearchParams(search);
  for (const name of ['code', 'state', 'error', 'error_description', 'session_state', 'iss']) {
    parameters.delete(name);
  }
  const rest = parameters.toString();
  return rest ? `?${rest}` : '';
}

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

  // One sign-in and one refresh at a time: the element asks for its token in parallel calls, which must share the same
  // state and verifier, and the same use of a refresh token the provider may rotate.
  let signingIn: Promise<void> | undefined;
  let refreshing: Promise<Tokens> | undefined;

  function signIn(): Promise<void> {
    return (signingIn ??= startSignIn().catch(error => {
      signingIn = undefined;
      throw error;
    }));
  }

  async function startSignIn(): Promise<void> {
    const verifier = randomString();
    const state = randomString();
    const search = withoutReturnParameters(deps.search?.() ?? '');
    deps.storage.setItem(PENDING, JSON.stringify({ verifier, state, search, hash: deps.hash?.() ?? '' }));
    deps.redirect(authorizeUrl(await provider(), config, await challengeOf(verifier), state));
  }

  function refresh(refreshToken: string): Promise<Tokens> {
    return (refreshing ??= provider()
      .then(metadata => refreshTokens(metadata, config, refreshToken, deps.fetch, deps.now))
      .then(tokens => {
        store(tokens);
        return tokens;
      })
      .finally(() => {
        refreshing = undefined;
      }));
  }

  type Pending = { verifier: string; state: string; search?: string; hash?: string };
  const pendingSignIn = (): Pending | null => {
    try {
      return JSON.parse(deps.storage.getItem(PENDING) ?? 'null') as Pending | null;
    } catch {
      return null;
    }
  };

  // On return from the provider (?code=...&state=... or ?error=...): checks the state, exchanges the code. True when
  // handled, false when the page was not opened by the provider; throws when the provider refused or the state differs.
  let returnedSearch = '';
  let returnedHash = '';
  async function complete(search: string): Promise<boolean> {
    const parameters = new URLSearchParams(search);
    const code = parameters.get('code');
    const refused = parameters.get('error');
    if (!code && !refused) {
      return false;
    }
    const pending = pendingSignIn();
    deps.storage.removeItem(PENDING);
    returnedSearch = pending?.search ?? '';
    returnedHash = pending?.hash ?? '';
    if (refused) {
      throw new Error(`OIDC sign-in refused: ${refused}`);
    }
    if (!pending || pending.state !== parameters.get('state')) {
      throw new Error('OIDC state mismatch');
    }
    store(await exchangeCode(await provider(), config, code as string, pending.verifier, deps.fetch, deps.now));
    return true;
  }

  // Forgets the tokens, then ends the provider's session and comes back to the page; without an end-session address, signs in again.
  async function signOut(): Promise<void> {
    deps.storage.removeItem(TOKENS);
    deps.storage.removeItem(PENDING);
    const address = logoutUrl(await provider(), config, config.redirectUri);
    deps.redirect(address ?? config.redirectUri);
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
        tokens = await refresh(tokens.refreshToken);
      } catch {
        await signIn();
        return null;
      }
    }
    return tokens.accessToken;
  };

  // The access token kept, as it is: the shell reads the name of the person signed in from it, never renewing it.
  const token = () => stored()?.accessToken ?? null;

  return { signIn, signOut, complete, session, token, returnedSearch: () => returnedSearch, returnedHash: () => returnedHash, signedIn: () => stored() !== null };
}
