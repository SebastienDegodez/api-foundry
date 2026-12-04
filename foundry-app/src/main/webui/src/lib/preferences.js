// The language and the colours of the element (E5.6, §11 Langues). Standalone
// (no host), the person chooses both in the element, and the browser remembers
// them. Inside Microcks (host "microcks"), both are Microcks' own: the colours
// follow its theme through the --foundry-* tokens, the language is its page's
// <html lang> (Microcks v2 has no language setting of its own), else the
// browser's; the element then offers neither choice (PO, 2026-12-04).
export const LANGUAGE_KEY = 'foundry.language';
export const THEME_KEY = 'foundry.theme';
export const PAPER = 'paper';
export const DEEP_INK = 'deep-ink';
const THEMES = [PAPER, DEEP_INK];

export function inherits(hostPage) {
  return hostPage === 'microcks';
}

// Whether the element offers its own language and colour choices.
export function offersChoices(hostPage) {
  return !inherits(hostPage);
}

export function languageOf({ hostPage, chosen, hostLanguage, browserLanguage }) {
  const own = inherits(hostPage) ? hostLanguage : chosen;
  return own || browserLanguage || 'en';
}

// The theme the element sets standalone: the one chosen, else the system's.
// Inside Microcks, none: the host's theme applies.
export function themeOf({ hostPage, chosen, prefersDark }) {
  if (inherits(hostPage)) {
    return null;
  }
  if (THEMES.includes(chosen)) {
    return chosen;
  }
  return prefersDark ? DEEP_INK : PAPER;
}

export function storageOf(window) {
  try {
    return window.localStorage;
  } catch (unavailable) {
    return undefined;
  }
}

// The browser's storage may be missing or refuse access (private mode, blocked
// site data): a choice then lasts until the page is closed.
export function recall(storage, key) {
  try {
    return storage?.getItem(key) ?? null;
  } catch (unavailable) {
    return null;
  }
}

export function keep(storage, key, value) {
  try {
    storage?.setItem(key, value);
  } catch (unavailable) {
    // kept for this page only
  }
}

// Inside Microcks, each change of the page's language; the answer stops it
// (the element is removed when the person leaves Foundry).
export function watchLanguage(page, onChange, Observer = globalThis.MutationObserver) {
  const observer = new Observer(onChange);
  observer.observe(page, { attributes: true, attributeFilter: ['lang'] });
  return () => observer.disconnect();
}

// Standalone, each switch of the system between light and dark; the answer
// stops it.
export function watchSystemColours(media, onChange) {
  if (!media?.addEventListener) {
    return () => {};
  }
  media.addEventListener('change', onChange);
  return () => media.removeEventListener('change', onChange);
}

// Answers that may arrive out of order (labels asked twice in a row): each
// call starts a turn and answers whether that turn is still the latest.
export function latestOnly() {
  let latest = 0;
  return () => {
    const turn = ++latest;
    return () => turn === latest;
  };
}
