// The session the standalone page holds with Foundry itself (PRD-access A1.5): Foundry signs the person in on the server
// and keeps only an HttpOnly cookie in the browser; the page never sees a token. It asks Foundry who is signed in, sends
// the person to sign in when no one is, and signs them out with a form post that names the session.

export type SignedInPerson = { name: string; logoutUrl: string };

export type CookieSessionDeps = {
  fetch: typeof fetch;
  redirect: (url: string) => void;
  location: { pathname: string; search: string; hash: string };
};

type Answer = { id?: unknown; name?: unknown; logoutUrl?: unknown };

const text = (value: unknown) => (typeof value === 'string' ? value.trim() : '');

// Who is signed in; null when no one is (the person is then sent to sign in, back to this page, its query and its hash)
// or when Foundry serves no session at all (a development server answers its own page).
export async function readCookieSession(deps: CookieSessionDeps): Promise<SignedInPerson | null> {
  let response: Response;
  try {
    response = await deps.fetch('/bff/user', { headers: { 'X-CSRF': '1', Accept: 'application/json' }, credentials: 'same-origin' });
  } catch {
    return null;
  }
  if (response.status === 401) {
    const { pathname, search, hash } = deps.location;
    deps.redirect(`/bff/login?returnUrl=${encodeURIComponent(`${pathname}${search}${hash}`)}`);
    return null;
  }
  if (!response.ok || !response.headers.get('Content-Type')?.includes('application/json')) {
    return null;
  }
  const answer = (await response.json()) as Answer;
  const name = text(answer.name) || text(answer.id);
  const logoutUrl = text(answer.logoutUrl);
  return name && logoutUrl ? { name, logoutUrl } : null;
}

// Ends the session: a form post to the address Foundry gave, which names the session; Foundry then sends the person to
// the provider to end theirs.
export function signOutOf(document: Document, logoutUrl: string): void {
  const form = document.createElement('form');
  form.method = 'post';
  form.action = logoutUrl;
  form.hidden = true;
  document.body.append(form);
  form.submit();
}

// Starts the session in the page: the avatar of the person signed in (show) and the sign-out button, which posts to the
// address Foundry gave. Nothing changes when no one is signed in.
export async function startCookieSession(
  deps: CookieSessionDeps & { document: Document; show: (name: string) => void }
): Promise<void> {
  const person = await readCookieSession(deps);
  if (!person) {
    return;
  }
  const signOutButton = deps.document.getElementById('sign-out');
  if (signOutButton) {
    signOutButton.hidden = false;
    signOutButton.addEventListener('click', () => signOutOf(deps.document, person.logoutUrl));
  }
  deps.show(person.name);
}
