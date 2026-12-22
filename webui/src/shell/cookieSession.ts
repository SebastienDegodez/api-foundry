// The session the standalone page holds with Foundry itself (PRD-access A1.5): Foundry signs the person in on the server
// and keeps only an HttpOnly cookie in the browser; the page never sees a token. It asks Foundry who is signed in, sends
// the person to sign in when no one is, and signs them out with a form post that names the session.

export type SignedInPerson = { name: string; logoutUrl: string };

export type CookieSessionDeps = {
  fetch: typeof fetch;
  redirect: (url: string) => void;
  location: { pathname: string; search: string; hash: string };
  // Told that no one is signed in at the address of a partner's portal.
  onSignedOutPortal?: () => void;
};

// The address of the portal of a partner company (FR-603), « #portal/<company> »: a person of that company signs in there at
// their own provider, so that the page never sends them to the sign-in of the people of the company.
const isPartnerPortal = (hash: string) => hash.startsWith('#portal/');

// Sends the person to the sign-in of the people of the company, back to this page, its query and its hash.
function sendToSignIn({ location: { pathname, search, hash }, redirect }: CookieSessionDeps): void {
  redirect(`/bff/login?returnUrl=${encodeURIComponent(`${pathname}${search}${hash}`)}`);
}

type Answer = { id?: unknown; name?: unknown; logoutUrl?: unknown };

const text = (value: unknown) => (typeof value === 'string' ? value.trim() : '');

// Who is signed in; null when no one is (the person is then sent to sign in, but from the address of a partner's portal) or
// when Foundry serves no session at all (a development server answers its own page).
export async function readCookieSession(deps: CookieSessionDeps): Promise<SignedInPerson | null> {
  let response: Response;
  try {
    response = await deps.fetch('/bff/user', { headers: { 'X-CSRF': '1', Accept: 'application/json' }, credentials: 'same-origin' });
  } catch {
    return null;
  }
  if (response.status === 401) {
    if (isPartnerPortal(deps.location.hash)) {
      deps.onSignedOutPortal?.();
    } else {
      sendToSignIn(deps);
    }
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
// address Foundry gave. Nothing changes when no one is signed in; a person who leaves the address of a partner's portal without
// having signed in there is then sent to sign in, as on any other page.
export async function startCookieSession(
  deps: CookieSessionDeps & { document: Document; show: (name: string) => void }
): Promise<void> {
  const onSignedOutPortal = () => {
    const page = deps.document.defaultView!;
    const left = () => {
      if (!isPartnerPortal(deps.location.hash)) {
        page.removeEventListener('hashchange', left);
        sendToSignIn(deps);
      }
    };
    page.addEventListener('hashchange', left);
  };
  const person = await readCookieSession({ ...deps, onSignedOutPortal });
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
