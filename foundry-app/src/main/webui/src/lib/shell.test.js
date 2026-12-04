import { describe, expect, it } from 'vitest';
import { DEEP_INK, LANGUAGE_KEY, PAPER, THEME_KEY, shellLabels, shellLanguage, shellTheme, startShell }
  from '../../public/foundry-shell.js';

// A page of the shell, enough for startShell: the elements it reads and writes.
function pageOf({ stored = {}, browserLanguage = 'en-US', dark = false } = {}) {
  const attributes = name => ({ values: {}, setAttribute(key, value) { this.values[key] = value; },
    getAttribute(key) { return this.values[key] ?? null; }, name });
  const listeners = {};
  const select = id => ({ id, value: '', options: [], listeners: {},
    addEventListener(type, listener) { this.listeners[type] = listener; } });
  const text = () => ({ textContent: '' });
  const elements = { preferences: attributes('nav'), language: select('language'), theme: select('theme'), 'language-label': text(),
    'theme-label': text(), 'theme-paper': text(), 'theme-deep-ink': text() };
  const root = { ...attributes('html'), dataset: {}, lang: '' };
  const foundry = attributes('microcks-foundry');
  const values = { ...stored };
  const media = { matches: dark, addEventListener: (type, listener) => (listeners[type] = listener) };
  const document = { documentElement: root, getElementById: id => elements[id],
    querySelector: selector => (selector === 'microcks-foundry' ? foundry : null) };
  const window = { localStorage: { getItem: key => values[key] ?? null, setItem: (key, value) => { values[key] = value; } },
    navigator: { language: browserLanguage }, matchMedia: () => media };
  return { document, window, root, foundry, elements, values, media, listeners };
}

describe('the Foundry shell around the element, standalone (E5.6, §11 Langues)', () => {
  it('speaks the language chosen, else the browser\'s, else English, among those it offers', () => {
    expect(shellLanguage('fr', 'en-US')).toBe('fr');
    expect(shellLanguage(null, 'fr-FR')).toBe('fr');
    expect(shellLanguage(null, 'de-DE')).toBe('en');
    expect(shellLanguage('xx', '')).toBe('en');
    expect(shellLanguage(null, undefined)).toBe('en');
  });

  it('wears the colours chosen, else the system\'s', () => {
    expect(shellTheme(PAPER, true)).toBe(PAPER);
    expect(shellTheme(DEEP_INK, false)).toBe(DEEP_INK);
    expect(shellTheme(null, true)).toBe(DEEP_INK);
    expect(shellTheme('purple', false)).toBe(PAPER);
  });

  it('names its pickers in English and in French', () => {
    expect(shellLabels('en')).toEqual({ preferences: 'Preferences', language: 'Language', theme: 'Colours',
      paper: 'Light', deepInk: 'Dark' });
    expect(shellLabels('fr')).toEqual({ preferences: 'Préférences', language: 'Langue', theme: 'Couleurs',
      paper: 'Clair', deepInk: 'Sombre' });
    expect(shellLabels('de')).toEqual(shellLabels('en'));
  });

  it('gives the element and its page the language and colours, the system\'s until chosen', () => {
    const page = pageOf({ browserLanguage: 'fr-FR', dark: true });
    startShell(page.document, page.window);

    expect(page.foundry.getAttribute('lang')).toBe('fr');
    expect(page.foundry.getAttribute('theme')).toBe(DEEP_INK);
    expect(page.root.lang).toBe('fr');
    expect(page.root.dataset.theme).toBe(DEEP_INK);
    expect(page.elements.language.value).toBe('fr');
    expect(page.elements.theme.value).toBe(DEEP_INK);
    expect(page.elements['language-label'].textContent).toBe('Langue');
    expect(page.elements['theme-paper'].textContent).toBe('Clair');
    expect(page.elements.preferences.getAttribute('aria-label')).toBe('Préférences');

    page.media.matches = false;
    page.listeners.change();
    expect(page.foundry.getAttribute('theme')).toBe(PAPER);
    expect(page.values[THEME_KEY]).toBeUndefined();
  });

  it('remembers a choice, passes it to the element at once, and stops following the system', () => {
    const page = pageOf({ stored: { [LANGUAGE_KEY]: 'en' } });
    startShell(page.document, page.window);
    expect(page.foundry.getAttribute('lang')).toBe('en');

    page.elements.language.value = 'fr';
    page.elements.language.listeners.change();
    page.elements.theme.value = DEEP_INK;
    page.elements.theme.listeners.change();

    expect(page.values[LANGUAGE_KEY]).toBe('fr');
    expect(page.values[THEME_KEY]).toBe(DEEP_INK);
    expect(page.foundry.getAttribute('lang')).toBe('fr');
    expect(page.foundry.getAttribute('theme')).toBe(DEEP_INK);
    expect(page.root.lang).toBe('fr');
    expect(page.root.dataset.theme).toBe(DEEP_INK);
    expect(page.elements['theme-label'].textContent).toBe('Couleurs');

    page.media.matches = false;
    page.listeners.change();
    expect(page.foundry.getAttribute('theme')).toBe(DEEP_INK);
  });

  it('goes on when the browser refuses its storage', () => {
    const page = pageOf();
    page.window.localStorage.getItem = () => { throw new Error('denied'); };
    page.window.localStorage.setItem = () => { throw new Error('denied'); };
    startShell(page.document, page.window);
    page.elements.language.value = 'fr';
    expect(() => page.elements.language.listeners.change()).not.toThrow();
    expect(page.foundry.getAttribute('lang')).toBe('fr');
  });

  it('keeps the colours picked on this page when the browser refuses its storage and the system changes', () => {
    const page = pageOf();
    page.window.localStorage.getItem = () => { throw new Error('denied'); };
    page.window.localStorage.setItem = () => { throw new Error('denied'); };
    startShell(page.document, page.window);
    page.elements.theme.value = DEEP_INK;
    page.elements.theme.listeners.change();

    page.media.matches = false;
    page.listeners.change();

    expect(page.foundry.getAttribute('theme')).toBe(DEEP_INK);
    expect(page.root.dataset.theme).toBe(DEEP_INK);
  });
});
