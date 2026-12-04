import { describe, expect, it } from 'vitest';
import { DEEP_INK, PAPER, keep, languageOf, offersChoices, recall, storageOf, themeOf } from './preferences.js';

describe('the language and colours of the element (E5.6, §11 Langues)', () => {
  it('standalone, offers both choices; inside Microcks, none', () => {
    expect(offersChoices('')).toBe(true);
    expect(offersChoices(undefined)).toBe(true);
    expect(offersChoices('microcks')).toBe(false);
  });

  it('standalone, speaks the language chosen, else the browser\'s, else English', () => {
    expect(languageOf({ hostPage: '', chosen: 'fr', hostLanguage: 'en', browserLanguage: 'en-US' })).toBe('fr');
    expect(languageOf({ hostPage: '', chosen: null, hostLanguage: 'en', browserLanguage: 'fr-FR' })).toBe('fr-FR');
    expect(languageOf({ hostPage: '', chosen: null, hostLanguage: '', browserLanguage: '' })).toBe('en');
  });

  it('inside Microcks, speaks the page\'s language whatever was chosen standalone, else the browser\'s', () => {
    expect(languageOf({ hostPage: 'microcks', chosen: 'en', hostLanguage: 'fr', browserLanguage: 'en-US' }))
      .toBe('fr');
    expect(languageOf({ hostPage: 'microcks', chosen: 'fr', hostLanguage: '', browserLanguage: 'en-US' }))
      .toBe('en-US');
    expect(languageOf({ hostPage: 'microcks', chosen: 'fr', hostLanguage: '', browserLanguage: '' })).toBe('en');
  });

  it('standalone, takes the colours chosen, else the system\'s', () => {
    expect(themeOf({ hostPage: '', chosen: PAPER, prefersDark: true })).toBe(PAPER);
    expect(themeOf({ hostPage: '', chosen: DEEP_INK, prefersDark: false })).toBe(DEEP_INK);
    expect(themeOf({ hostPage: '', chosen: null, prefersDark: true })).toBe(DEEP_INK);
    expect(themeOf({ hostPage: '', chosen: 'purple', prefersDark: false })).toBe(PAPER);
  });

  it('inside Microcks, sets no colours: the host\'s theme applies', () => {
    expect(themeOf({ hostPage: 'microcks', chosen: DEEP_INK, prefersDark: true })).toBeNull();
  });

  it('remembers a choice in the browser, and goes on without storage', () => {
    const values = {};
    const storage = { getItem: key => values[key] ?? null, setItem: (key, value) => { values[key] = value; } };
    keep(storage, 'foundry.theme', DEEP_INK);
    expect(recall(storage, 'foundry.theme')).toBe(DEEP_INK);
    expect(recall(storage, 'foundry.language')).toBeNull();

    const refusing = { getItem() { throw new Error('denied'); }, setItem() { throw new Error('denied'); } };
    expect(() => keep(refusing, 'foundry.theme', PAPER)).not.toThrow();
    expect(recall(refusing, 'foundry.theme')).toBeNull();
    expect(recall(undefined, 'foundry.theme')).toBeNull();
    expect(storageOf({ localStorage: storage })).toBe(storage);
    expect(storageOf({ get localStorage() { throw new Error('blocked'); } })).toBeUndefined();
  });
});
