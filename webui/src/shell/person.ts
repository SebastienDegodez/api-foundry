// The person signed in on the standalone shell, as its avatar shows them (EP-001-S17): the name their access token
// carries, read without checking the token (Foundry checks it on every call; the shell only shows the name), and its
// initials.
type Claims = { name?: unknown; given_name?: unknown; family_name?: unknown; preferred_username?: unknown };

const text = (value: unknown) => (typeof value === 'string' ? value.trim() : '');

function claimsOf(token: string): Claims | null {
  const payload = token.split('.')[1];
  if (!payload) {
    return null;
  }
  try {
    const binary = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
    const claims: unknown = JSON.parse(new TextDecoder().decode(Uint8Array.from(binary, character => character.charCodeAt(0))));
    return typeof claims === 'object' && claims !== null ? claims : null;
  } catch {
    return null;
  }
}

// Their name, else their given and family names, else their user name; null when the token names nobody.
export function nameOf(token: string | null): string | null {
  const claims = token ? claimsOf(token) : null;
  if (!claims) {
    return null;
  }
  const given = [text(claims.given_name), text(claims.family_name)].filter(Boolean).join(' ');
  return text(claims.name) || given || text(claims.preferred_username) || null;
}

// The first letters of their first and last names, else the first two letters of their one name, in capitals.
export function initialsOf(name: string): string {
  const words = name.trim().split(/\s+/).map(word => Array.from(word));
  const first = words[0] ?? [];
  const last = words.length > 1 ? (words[words.length - 1] ?? []) : [];
  const letters = last.length > 0 ? [first[0], last[0]] : first.slice(0, 2);
  return letters.join('').toLocaleUpperCase();
}
