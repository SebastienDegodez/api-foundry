// The Foundry shell (E5.6, §11 Langues; PO 2026-12-04): the standalone page
// around <microcks-foundry> (index.html). The shell, not the element, owns the
// language and the colours: it offers both pickers, remembers the choices in
// the browser (foundry.language, foundry.theme) and passes them to the element
// through its lang and theme attributes, and to its own page through
// <html lang> and <html data-theme>. Until the person chooses, the colours
// follow the system. Inside Microcks there is no shell: the element takes the
// language of Microcks' page and wears Microcks' theme.
export const LANGUAGE_KEY = 'foundry.language';
export const THEME_KEY = 'foundry.theme';
export const PAPER = 'paper';
export const DEEP_INK = 'deep-ink';
const LANGUAGES = ['en', 'fr'];
const THEMES = [PAPER, DEEP_INK];
const LABELS = {
  en: { preferences: 'Preferences', language: 'Language', theme: 'Colours', paper: 'Light', deepInk: 'Dark' },
  fr: { preferences: 'Préférences', language: 'Langue', theme: 'Couleurs', paper: 'Clair', deepInk: 'Sombre' }
};

// The language chosen, else the browser's, else English, among those offered.
export function shellLanguage(chosen, browserLanguage) {
  const wanted = [chosen, String(browserLanguage ?? '').slice(0, 2).toLowerCase()];
  return wanted.find(language => LANGUAGES.includes(language)) ?? 'en';
}

// The colours chosen, else the system's.
export function shellTheme(chosen, prefersDark) {
  if (THEMES.includes(chosen)) {
    return chosen;
  }
  return prefersDark ? DEEP_INK : PAPER;
}

export function shellLabels(language) {
  return LABELS[language] ?? LABELS.en;
}

// The browser's storage may be missing or refuse access (private mode, blocked
// site data): a choice then lasts until the page is closed.
function recall(window, key) {
  try {
    return window.localStorage?.getItem(key) ?? null;
  } catch (unavailable) {
    return null;
  }
}

function keep(window, key, value) {
  try {
    window.localStorage?.setItem(key, value);
  } catch (unavailable) {
    // kept for this page only
  }
}

// Runs before the element's own module (index.html loads it first), so the
// element starts with its language and asks for its labels once.
export function startShell(document, window) {
  const page = document.documentElement;
  const foundry = document.querySelector('microcks-foundry');
  const languagePicker = document.getElementById('language');
  const themePicker = document.getElementById('theme');
  const system = window.matchMedia?.('(prefers-color-scheme: dark)');

  function speak(language) {
    const labels = shellLabels(language);
    page.lang = language;
    foundry?.setAttribute('lang', language);
    languagePicker.value = language;
    document.getElementById('preferences')?.setAttribute('aria-label', labels.preferences);
    document.getElementById('language-label').textContent = labels.language;
    document.getElementById('theme-label').textContent = labels.theme;
    document.getElementById('theme-paper').textContent = labels.paper;
    document.getElementById('theme-deep-ink').textContent = labels.deepInk;
  }

  function paint(theme) {
    page.dataset.theme = theme;
    foundry?.setAttribute('theme', theme);
    themePicker.value = theme;
  }

  // A choice made on this page outlives a storage that refuses it.
  let chosenTheme = null;
  const colours = () => shellTheme(chosenTheme ?? recall(window, THEME_KEY), system?.matches === true);
  speak(shellLanguage(recall(window, LANGUAGE_KEY), window.navigator?.language));
  paint(colours());
  system?.addEventListener?.('change', () => paint(colours()));
  languagePicker.addEventListener('change', () => {
    keep(window, LANGUAGE_KEY, languagePicker.value);
    speak(shellLanguage(languagePicker.value, ''));
  });
  themePicker.addEventListener('change', () => {
    chosenTheme = themePicker.value;
    keep(window, THEME_KEY, themePicker.value);
    paint(shellTheme(themePicker.value, false));
  });
}
