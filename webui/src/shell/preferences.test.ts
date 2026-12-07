import { describe, expect, it } from 'vitest';
import { keep, otherTheme, recall, shellLanguage, shellTheme } from './preferences';

describe('the choices of the shell', () => {
  it('takes the language chosen, else the browser\'s, else English', () => {
    expect(shellLanguage('fr', 'en-US')).toBe('fr');
    expect(shellLanguage(null, 'fr-FR')).toBe('fr');
    expect(shellLanguage('de', 'de-DE')).toBe('en');
    expect(shellLanguage(null, undefined)).toBe('en');
  });

  it('takes the colours chosen, else the system\'s', () => {
    expect(shellTheme('paper', true)).toBe('paper');
    expect(shellTheme(null, true)).toBe('deep-ink');
    expect(shellTheme('other', false)).toBe('paper');
  });

  it('switches the colours to dark from light, and to light from dark', () => {
    expect(otherTheme('paper')).toBe('deep-ink');
    expect(otherTheme('deep-ink')).toBe('paper');
  });

  it('survives a storage that refuses access', () => {
    const refusing = { getItem: () => { throw new Error('blocked'); }, setItem: () => { throw new Error('blocked'); } };
    expect(recall(refusing, 'k')).toBeNull();
    expect(() => keep(refusing, 'k', 'v')).not.toThrow();
    expect(recall(undefined, 'k')).toBeNull();
  });
});
