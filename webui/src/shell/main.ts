// Entry of the standalone shell (index.html): owns the language and colour pickers, the OIDC login when the page
// configures one, and passes lang, theme and a `session` function to <microcks-foundry>.
import { defineFoundryElement, type MicrocksFoundryElement } from '../element/MicrocksFoundryElement';
import './brand.css';
import { createLogin, oidcConfigOf } from './login';
import { LANGUAGE_KEY, SHELL_LABELS, THEME_KEY, keep, recall, shellLanguage, shellTheme } from './preferences';

function startPreferences(document: Document, window: Window, element: HTMLElement): void {
  const page = document.documentElement;
  const languagePicker = document.getElementById('language') as HTMLSelectElement;
  const themePicker = document.getElementById('theme') as HTMLSelectElement;
  const system = window.matchMedia?.('(prefers-color-scheme: dark)');
  let chosenTheme: string | null = null;

  const speak = (language: string) => {
    const labels = SHELL_LABELS[language] ?? SHELL_LABELS.en!;
    page.lang = language;
    element.setAttribute('lang', language);
    languagePicker.value = language;
    document.getElementById('preferences')?.setAttribute('aria-label', labels.preferences);
    document.getElementById('language-label')!.textContent = labels.language;
    document.getElementById('theme-label')!.textContent = labels.theme;
    document.getElementById('theme-paper')!.textContent = labels.paper;
    document.getElementById('theme-deep-ink')!.textContent = labels.deepInk;
  };
  const paint = (theme: string) => {
    page.dataset.theme = theme;
    element.setAttribute('theme', theme);
    themePicker.value = theme;
  };
  const colours = () => shellTheme(chosenTheme ?? recall(window.localStorage, THEME_KEY), system?.matches === true);

  speak(shellLanguage(recall(window.localStorage, LANGUAGE_KEY), window.navigator.language));
  paint(colours());
  system?.addEventListener?.('change', () => paint(colours()));
  languagePicker.addEventListener('change', () => {
    keep(window.localStorage, LANGUAGE_KEY, languagePicker.value);
    speak(shellLanguage(languagePicker.value, ''));
  });
  themePicker.addEventListener('change', () => {
    chosenTheme = themePicker.value;
    keep(window.localStorage, THEME_KEY, themePicker.value);
    paint(shellTheme(themePicker.value, false));
  });
}

async function startLogin(element: MicrocksFoundryElement): Promise<void> {
  const redirectUri = `${window.location.origin}${window.location.pathname}`;
  const config = oidcConfigOf(document, redirectUri);
  if (!config) {
    return; // no login configured: the cookie session of Foundry applies
  }
  const login = createLogin(config, {
    storage: window.sessionStorage,
    fetch: window.fetch.bind(window),
    now: Date.now,
    redirect: url => window.location.assign(url)
  });
  const back = new URLSearchParams(window.location.search);
  try {
    await login.complete(window.location.search);
  } catch (error) {
    // The provider refused or the return is not ours: show why, and do not send the person back to it in a loop.
    element.setAttribute('data-login-error', error instanceof Error ? error.message : String(error));
    console.error(error);
    return;
  } finally {
    if (back.has('code') || back.has('error')) {
      window.history.replaceState(null, '', redirectUri);
    }
  }
  element.session = login.session;
}

defineFoundryElement();
const element = document.querySelector('microcks-foundry') as MicrocksFoundryElement;
startPreferences(document, window, element);
void startLogin(element);

