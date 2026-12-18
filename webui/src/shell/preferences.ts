// The choices of the standalone shell (E5.6, §11 Langues): language and light/dark, kept in the browser.
export const LANGUAGE_KEY = 'foundry.language';
export const THEME_KEY = 'foundry.theme';
export const PAPER = 'paper';
export const DEEP_INK = 'deep-ink';
export const LANGUAGES = ['en', 'fr'];
export const THEMES = [PAPER, DEEP_INK];

// The avatar's name is read aloud: « Signed in as Karim Alaoui » ({0}: the name).
export const SHELL_LABELS: Record<string, { preferences: string; language: string; deepInk: string; signOut: string; signedInAs: string }> = {
  en: { preferences: 'Preferences', language: 'Language', deepInk: 'Dark colours', signOut: 'Sign out', signedInAs: 'Signed in as {0}' },
  fr: { preferences: 'Préférences', language: 'Langue', deepInk: 'Couleurs sombres', signOut: 'Se déconnecter', signedInAs: 'Session de {0}' }
};

// The language chosen, else the browser's, else English, among those offered.
export function shellLanguage(chosen: string | null, browserLanguage: string | undefined): string {
  const wanted = [chosen, String(browserLanguage ?? '').slice(0, 2).toLowerCase()];
  return wanted.find((language): language is string => language !== null && LANGUAGES.includes(language)) ?? 'en';
}

// The colours chosen, else the system's.
export function shellTheme(chosen: string | null, prefersDark: boolean): string {
  if (chosen !== null && THEMES.includes(chosen)) {
    return chosen;
  }
  return prefersDark ? DEEP_INK : PAPER;
}

// The colours the theme button switches to: dark from light, light from dark.
export function otherTheme(theme: string): string {
  return theme === DEEP_INK ? PAPER : DEEP_INK;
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
