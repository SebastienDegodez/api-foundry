import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { adoptTheme, tokensOf } from './theme.js';

const css = readFileSync(new URL('../theme/foundry-theme.css', import.meta.url), 'utf8');
const component = readFileSync(new URL('../MicrocksFoundry.svelte', import.meta.url), 'utf8');

describe('the theme tokens (E5.6)', () => {
  it('Deep Ink sets every token Paper sets, with other values', () => {
    const paper = tokensOf(css, ':root');
    const deepInk = tokensOf(css, ".dark");
    expect(Object.keys(deepInk)).toEqual(Object.keys(paper));
    Object.keys(paper).forEach(name => expect(deepInk[name]).not.toBe(paper[name]));
  });

  it('the element falls back on Paper when no host sheet is there', () => {
    const paper = tokensOf(css, ':root');
    const fallbacks = Object.fromEntries([...component.matchAll(/var\(--foundry-([\w-]+), ([^)]+)\)/g)]
      .map(match => [match[1], match[2].trim()]));
    expect(fallbacks).toEqual(paper);
  });

  it('is adopted once per document, after the host\'s own sheets', () => {
    const document = { adoptedStyleSheets: ['host'] };
    const newSheet = () => ({ replaceSync(text) { this.text = text; } });
    adoptTheme(document, css, newSheet);
    adoptTheme(document, css, newSheet);
    expect(document.adoptedStyleSheets).toHaveLength(2);
    expect(document.adoptedStyleSheets[0]).toBe('host');
    expect(document.adoptedStyleSheets[1].text).toBe(css);
  });
});
