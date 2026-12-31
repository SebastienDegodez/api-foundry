// The choices of the standalone shell (E5.6, §11 Langues): language and light/dark, kept in the browser.
export const LANGUAGE_KEY = 'foundry.language';
export const THEME_KEY = 'foundry.theme';
export const PAPER = 'paper';
export const DEEP_INK = 'deep-ink';
// Each language under its own name, as its readers call it.
export const LANGUAGES = [{ code: 'fr', name: 'Français' }, { code: 'en', name: 'English' }];
export const THEMES = [PAPER, DEEP_INK];

// The language chosen, else the browser's, else English, among those offered.
export function shellLanguage(chosen: string | null, browserLanguage: string | undefined): string {
  const wanted = [chosen, String(browserLanguage ?? '').slice(0, 2).toLowerCase()];
  return wanted.find((language): language is string => LANGUAGES.some(({ code }) => code === language)) ?? 'en';
}

// The colours chosen, else the system's.
export function shellTheme(chosen: string | null, prefersDark: boolean): string {
  if (chosen !== null && THEMES.includes(chosen)) {
    return chosen;
  }
  return prefersDark ? DEEP_INK : PAPER;
}

// The storage may be missing or refuse access (private mode): a choice then lasts until the page closes.
export function recall(storage: Pick<Storage, 'getItem'> | undefined, key: string): string | null {
  try {
    return storage?.getItem(key) ?? null;
  } catch {
    return null;
  }
}

export function keep(storage: Pick<Storage, 'setItem'> | undefined, key: string, value: string): void {
  try {
    storage?.setItem(key, value);
  } catch {
    // kept for this page only
  }
}
