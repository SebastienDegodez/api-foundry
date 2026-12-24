// The person's session as the element sends it (PRD H12): inside a host page, the access token the host gives through
// the element's `session` property, else, inside Microcks, the keycloak-js instance Microcks publishes as
// window.keycloak, renewed first when it is about to expire. Standalone, none: the browser's own Foundry session (a
// cookie, signed in on the server) is used.
const MIN_VALIDITY_SECONDS = 30;

export type Session = () => string | null | undefined | Promise<string | null | undefined>;

type Keycloak = { token?: string; updateToken(minValidity: number): Promise<unknown> };

export async function bearerToken(
  session: Session | undefined,
  host: string,
  scope: { keycloak?: Keycloak } = globalThis as { keycloak?: Keycloak }
): Promise<string | null> {
  if (typeof session === 'function') {
    return (await session()) ?? null;
  }
  if (host !== 'microcks' || !scope.keycloak?.token) {
    return null;
  }
  try {
    await scope.keycloak.updateToken(MIN_VALIDITY_SECONDS);
  } catch {
    // Microcks signs the person in again itself; Foundry asks no login of its own.
  }
  return scope.keycloak.token ?? null;
}

// The bearer token when there is one; otherwise Foundry reads its session cookie, which signs a call in only when it
// carries X-CSRF: a page of another origin sends the cookie but cannot add the header.
// A person who belongs to several team spaces names the one they work in; anyone else leaves it out.
export function authorization(token: string | null, teamSpace?: string): Record<string, string> {
  return { ...(token ? { Authorization: `Bearer ${token}` } : { 'X-CSRF': '1' }), ...(teamSpace ? { 'Foundry-Team-Space': teamSpace } : {}) };
}
