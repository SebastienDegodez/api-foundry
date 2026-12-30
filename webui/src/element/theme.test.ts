import { describe, expect, it } from 'vitest';
import { elementCss, shadowTheme } from './theme';

// The first sheet rooted neither under .foundry (the frame, the picker) nor on a component the screens share is a screen's.
const FIRST_SCREEN = /@scope \((?!\.foundry|span\.api-chip|dialog\.confirmation-window|\.issued-tokens|\.token-table|\.answer-list|\.access-line|code\.deprecated-field|span\.deprecated-mark|\.folded-text|tr\.field-meaning|\.agent-history|\.agent-administration|\[role='tablist'\]\.tabs)/;

describe('shadowTheme', () => {
  it('turns the element selectors into :host and leaves the page rules to the page', () => {
    const css = shadowTheme(`:root { --foundry-ink: a; }
:root[data-theme='deep-ink'], microcks-foundry[theme='deep-ink'], .dark { --foundry-ink: b; }
.dark:has(microcks-foundry[host='microcks']) { --foundry-ink: c; }`);
    expect(css).not.toContain(':root');
    expect(css).not.toContain(':has');
    expect(css).not.toContain('--foundry-ink: a');
    expect(css).toContain(":host([theme='deep-ink'])");
    expect(css).toContain('--foundry-ink: b');
  });

  it('keeps Deep Ink in the sheet of the element', () => {
    expect(elementCss).toContain(":host([theme='deep-ink'])");
    expect(elementCss).toContain('var(--foundry-ink');
  });

  it('holds the sheet of every component, each scoped to its root, the page frame first', () => {
    const scopes = [...elementCss.matchAll(/@scope \(([^)]*)\)/g)].map(found => found[1]);
    expect(scopes[0]).toBe('.foundry');
    expect(scopes).toEqual(expect.arrayContaining(['section.review', '#settings', 'nav.navigation.grouped', 'div.search', 'section.onboarding']));
  });

  it('puts the shared file picker after the page frame and before the screens', () => {
    const frame = elementCss.indexOf('.foundry) to (');
    const picker = elementCss.indexOf('.file-picker {');
    const screens = elementCss.search(FIRST_SCREEN);
    expect(frame).toBeGreaterThan(-1);
    expect(picker).toBeGreaterThan(frame);
    expect(screens).toBeGreaterThan(picker);
  });

  it('puts the components the screens share after the page frame and before the screens', () => {
    const frame = elementCss.indexOf('.foundry) to (');
    const chip = elementCss.indexOf('@scope (span.api-chip)');
    const screens = elementCss.search(FIRST_SCREEN);
    expect(chip).toBeGreaterThan(frame);
    expect(screens).toBeGreaterThan(chip);
  });

  it('shares a button primitive without specificity, so that a screen rule writes only what differs', () => {
    const unscoped = [...elementCss.matchAll(/^([^\s@}][^{\n]*)\{/gm)].map(found => (found[1] ?? '').trim());
    const primitive = unscoped.filter(selector => /\.(primary|secondary)\b/.test(selector));
    expect(primitive).toContain(':where(:is(button, a, label):is(.primary, .secondary))');
    primitive.forEach(selector => expect(selector).toMatch(/^:where\(.*\)$/));
  });
});
