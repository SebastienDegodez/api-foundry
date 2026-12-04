import { describe, expect, it } from 'vitest';
import { inherits, languageOf, latestOnly, watchLanguage } from './preferences.js';

describe('the language of the element (E5.6, §11 Langues)', () => {
  it('inherits from Microcks only', () => {
    expect(inherits('microcks')).toBe(true);
    expect(inherits('')).toBe(false);
    expect(inherits(undefined)).toBe(false);
  });

  it('speaks its own lang attribute first, whatever the page or the browser speak', () => {
    expect(languageOf({ own: 'fr', hostLanguage: 'en', browserLanguage: 'en-US' })).toBe('fr');
    expect(languageOf({ own: 'en', hostLanguage: 'fr', browserLanguage: 'fr-FR' })).toBe('en');
  });

  it('else the host page\'s <html lang>, as Microcks gives it when it has one', () => {
    expect(languageOf({ own: null, hostLanguage: 'fr', browserLanguage: 'en-US' })).toBe('fr');
    expect(languageOf({ own: '', hostLanguage: 'fr', browserLanguage: 'en-US' })).toBe('fr');
  });

  it('else the browser\'s language, else English', () => {
    expect(languageOf({ own: null, hostLanguage: '', browserLanguage: 'fr-FR' })).toBe('fr-FR');
    expect(languageOf({ own: null, hostLanguage: '', browserLanguage: '' })).toBe('en');
    expect(languageOf({})).toBe('en');
  });

  it('watches a lang attribute until stopped, so a closed element asks nothing more', () => {
    const observers = [];
    class Observer {
      constructor(callback) { this.callback = callback; this.watching = false; observers.push(this); }
      observe(target, options) { this.target = target; this.options = options; this.watching = true; }
      disconnect() { this.watching = false; }
    }
    const element = {};
    let changes = 0;
    const stop = watchLanguage(element, () => changes++, Observer);
    expect(observers[0].target).toBe(element);
    expect(observers[0].options).toEqual({ attributes: true, attributeFilter: ['lang'] });
    expect(observers[0].watching).toBe(true);
    observers[0].callback();
    expect(changes).toBe(1);
    stop();
    expect(observers[0].watching).toBe(false);
  });

  it('keeps only the latest of overlapping answers', () => {
    const turn = latestOnly();
    const first = turn();
    const second = turn();
    expect(first()).toBe(false);
    expect(second()).toBe(true);
  });
});
