// Entry of the standalone shell (index.html): keeps the language and the colours the person chooses and the session Foundry holds
// itself (a cookie), passes lang and theme to <microcks-foundry>, and tells it the account its top bar shows.
import type { HostAccount } from '../app/AccountMenu/HostAccount';
import { defineFoundryElement, type MicrocksFoundryElement } from '../element/MicrocksFoundryElement';
import './brand.css';
import { startCookieSession } from './cookieSession';
import { DEEP_INK, LANGUAGE_KEY, LANGUAGES, PAPER, THEME_KEY, keep, recall, shellLanguage, shellTheme } from './preferences';

// The choices of the person, applied to the page and to the element; returns how to tell who is signed in.
function startAccount(document: Document, window: Window, element: MicrocksFoundryElement): (person: HostAccount['person']) => void {
  const page = document.documentElement;
  const system = window.matchMedia?.('(prefers-color-scheme: dark)');
  let chosenTheme: string | null = null;
  let person: HostAccount['person'] = null;

  const colours = () => shellTheme(chosenTheme ?? recall(window.localStorage, THEME_KEY), system?.matches === true);
  const speak = (language: string) => {
    page.lang = language;
    element.setAttribute('lang', language);
  };
  const paint = () => {
    const theme = colours();
    page.dataset.theme = theme;
    element.setAttribute('theme', theme);
    element.account = {
      person,
      languages: LANGUAGES,
      dark: theme === DEEP_INK,
      onLanguage: language => {
        keep(window.localStorage, LANGUAGE_KEY, language);
        speak(language);
      },
      onDark: dark => {
        chosenTheme = dark ? DEEP_INK : PAPER;
        keep(window.localStorage, THEME_KEY, chosenTheme);
        paint();
      }
    };
  };

  speak(shellLanguage(recall(window.localStorage, LANGUAGE_KEY), window.navigator.language));
  paint();
  system?.addEventListener?.('change', paint);
  return signedIn => {
    person = signedIn;
    paint();
  };
}

const element = document.querySelector('microcks-foundry') as MicrocksFoundryElement;
// The element joins the page once Foundry's session is read, so that its first calls are signed in.
// It leaves the page before it is upgraded, so that nothing renders without the session.
const parent = element.parentNode;
const next = element.nextSibling;
element.remove();
defineFoundryElement();
customElements.upgrade(element); // a detached element is not upgraded by `define`
void startCookieSession({
  fetch: window.fetch.bind(window),
  redirect: url => window.location.assign(url),
  location: window.location,
  document,
  show: startAccount(document, window, element)
}).finally(() => {
  parent?.insertBefore(element, next);
});
