// Entry of the standalone shell (index.html): owns the language picker and the colours button, the session Foundry holds
// itself (a cookie), with the avatar of the person signed in, and passes lang and theme to <microcks-foundry>.
import { defineFoundryElement } from '../element/MicrocksFoundryElement';
import './brand.css';
import { startCookieSession } from './cookieSession';
import { initialsOf } from './person';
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

// The avatar of the person signed in (EP-001-S17): their initials, their name on hover.
function showPerson(document: Document, name: string): void {
  const avatar = document.getElementById('avatar');
  if (!avatar) {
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

const element = document.querySelector('microcks-foundry') as HTMLElement;
// The element joins the page once Foundry's session is read, so that its first calls are signed in.
// It leaves the page before it is upgraded, so that nothing renders without the session.
const parent = element.parentNode;
const next = element.nextSibling;
element.remove();
defineFoundryElement();
customElements.upgrade(element); // a detached element is not upgraded by `define`
startPreferences(document, window, element);
void startCookieSession({
  fetch: window.fetch.bind(window),
  redirect: url => window.location.assign(url),
  location: window.location,
  document,
  show: name => showPerson(document, name)
}).finally(() => {
  parent?.insertBefore(element, next);
});
