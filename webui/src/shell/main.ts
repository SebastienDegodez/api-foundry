// Entry of the standalone shell (index.html): owns the language picker and the colours button, the OIDC login when the page
// configures one, else the session Foundry holds itself (a cookie), with the avatar of the person signed in, and passes
// lang, theme and a `session` function to <microcks-foundry>.
import { defineFoundryElement, type MicrocksFoundryElement } from '../element/MicrocksFoundryElement';
import './brand.css';
import { readCookieSession, signOutOf } from './cookieSession';
import { createLogin, oidcConfigOf } from './login';
import { initialsOf, nameOf } from './person';
import { DEEP_INK, LANGUAGE_KEY, SHELL_LABELS, THEME_KEY, keep, otherTheme, recall, shellLanguage, shellTheme } from './preferences';

// The avatar's name, read aloud in the language of the page.
function labelAvatar(document: Document): void {
  const avatar = document.getElementById('avatar');
  const name = avatar?.dataset.name;
  if (avatar && name) {
    const labels = SHELL_LABELS[document.documentElement.lang] ?? SHELL_LABELS.en!;
    avatar.setAttribute('aria-label', labels.signedInAs.replace('{0}', name));
  }
}

// The avatar of the person signed in (EP-001-S17): their initials, their name on hover; none when the token names nobody.
function showPerson(document: Document, name: string | null): void {
  const avatar = document.getElementById('avatar');
  if (!avatar || !name) {
    return;
  }
  avatar.textContent = initialsOf(name);
  avatar.title = name;
  avatar.dataset.name = name;
  avatar.hidden = false;
  document.documentElement.dataset.signedIn = 'true';
  labelAvatar(document);
}

function startPreferences(document: Document, window: Window, element: HTMLElement): void {
  const page = document.documentElement;
  const languagePicker = document.getElementById('language') as HTMLSelectElement;
  const themeButton = document.getElementById('theme') as HTMLButtonElement;
  const system = window.matchMedia?.('(prefers-color-scheme: dark)');
  let chosenTheme: string | null = null;

  const speak = (language: string) => {
    const labels = SHELL_LABELS[language] ?? SHELL_LABELS.en!;
    page.lang = language;
    element.setAttribute('lang', language);
    languagePicker.value = language;
    document.getElementById('preferences')?.setAttribute('aria-label', labels.preferences);
    document.getElementById('language-label')!.textContent = labels.language;
    themeButton.setAttribute('aria-label', labels.deepInk);
    const signOutButton = document.getElementById('sign-out') as HTMLButtonElement;
    signOutButton.setAttribute('aria-label', labels.signOut);
    signOutButton.title = labels.signOut;
    labelAvatar(document);
  };
  const paint = (theme: string) => {
    page.dataset.theme = theme;
    element.setAttribute('theme', theme);
    themeButton.setAttribute('aria-pressed', String(theme === DEEP_INK));
  };
  const colours = () => shellTheme(chosenTheme ?? recall(window.localStorage, THEME_KEY), system?.matches === true);

  speak(shellLanguage(recall(window.localStorage, LANGUAGE_KEY), window.navigator.language));
  paint(colours());
  system?.addEventListener?.('change', () => paint(colours()));
  languagePicker.addEventListener('change', () => {
    keep(window.localStorage, LANGUAGE_KEY, languagePicker.value);
    speak(shellLanguage(languagePicker.value, ''));
  });
  themeButton.addEventListener('click', () => {
    chosenTheme = otherTheme(page.dataset.theme ?? '');
    keep(window.localStorage, THEME_KEY, chosenTheme);
    paint(chosenTheme);
  });
}

async function startLogin(element: MicrocksFoundryElement): Promise<void> {
  const redirectUri = `${window.location.origin}${window.location.pathname}`;
  const config = oidcConfigOf(document, redirectUri);
  if (!config) {
    await startCookieSession(); // no login configured in the page: Foundry signs the person in on the server
    return;
  }
  const login = createLogin(config, {
    storage: window.sessionStorage,
    fetch: window.fetch.bind(window),
    now: Date.now,
    redirect: url => window.location.assign(url),
    search: () => window.location.search,
    hash: () => window.location.hash
  });
  const signOutButton = document.getElementById('sign-out') as HTMLButtonElement;
  signOutButton.hidden = false;
  signOutButton.addEventListener('click', () => {
    void login.signOut();
  });
  const back = new URLSearchParams(window.location.search);
  try {
    await login.complete(window.location.search);
    element.session = login.session;
  } catch (error) {
    // The provider refused or the return is not ours: show why, and do not send the person back to it in a loop.
    element.setAttribute('data-login-error', error instanceof Error ? error.message : String(error));
    console.error(error);
  } finally {
    if (back.has('code') || back.has('error')) {
      window.history.replaceState(null, '', `${redirectUri}${login.returnedSearch()}${login.returnedHash()}`);
    }
    showPerson(document, nameOf(login.token()));
  }
}

// The session Foundry holds itself (a cookie): the person's avatar and the sign-out, or the way to the sign-in.
async function startCookieSession(): Promise<void> {
  const person = await readCookieSession({
    fetch: window.fetch.bind(window),
    redirect: url => window.location.assign(url),
    location: window.location
  });
  if (!person) {
    return;
  }
  const signOutButton = document.getElementById('sign-out') as HTMLButtonElement;
  signOutButton.hidden = false;
  signOutButton.addEventListener('click', () => signOutOf(document, person.logoutUrl));
  showPerson(document, person.name);
}

const element = document.querySelector('microcks-foundry') as MicrocksFoundryElement;
// The element joins the page once the session is known (the token set and the address restored, or Foundry's cookie
// session read), so that its first calls are signed in and it reads the review link (?proposal=) the person came with.
// It leaves the page before it is upgraded, so that nothing renders without the session.
const parent = element.parentNode;
const next = element.nextSibling;
element.remove();
defineFoundryElement();
customElements.upgrade(element); // a detached element is not upgraded by `define`
startPreferences(document, window, element);
void startLogin(element).finally(() => {
  parent?.insertBefore(element, next);
});
