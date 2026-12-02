// The person's session as the element sends it (PRD H12): inside a host page,
// the access token the host gives through the element's `session` property,
// else, inside Microcks, the keycloak-js instance Microcks publishes as
// window.keycloak, renewed first when it is about to expire. Stand-alone,
// none: the browser's own Foundry session (a cookie) is used.
const MIN_VALIDITY_SECONDS = 30;

export async function bearerToken(session, host, scope = globalThis) {
  if (typeof session === 'function') {
    return session();
  }
  if (host !== 'microcks' || !scope.keycloak?.token) {
    return null;
  }
  return renewed(scope.keycloak);
}

async function renewed(keycloak) {
  try {
    await keycloak.updateToken(MIN_VALIDITY_SECONDS);
  } catch (expired) {
    // Microcks signs the person in again itself; Foundry asks no login of its own.
  }
  return keycloak.token;
}

export function authorization(token) {
  return token ? { Authorization: `Bearer ${token}` } : {};
}
