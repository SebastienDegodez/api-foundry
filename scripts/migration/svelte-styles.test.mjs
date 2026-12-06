import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { COMPONENTS, namesRoot, portStyle, scopedSelectors, unglobal } from './svelte-styles.mjs';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const card = { tag: 'section', id: 'path-patterns', classes: ['zone', 'card'] };

test('a selector that may start at the root gets its :scope form too', () => {
  assert.equal(scopedSelectors('.card h3, td', card), '.card h3,\n:scope.card h3,\ntd');
  assert.equal(scopedSelectors('section.zone:hover', card), 'section.zone:hover,\nsection:scope.zone:hover');
  assert.equal(scopedSelectors('.other .card', card), '.other .card');
});

test('with several roots, the :scope form keeps the type of the root it names', () => {
  const roots = [{ tag: 'table', classes: ['coverage-table'] }, { tag: 'p', classes: ['empty'] }];
  assert.equal(scopedSelectors('table, .empty', roots), 'table,\ntable:scope,\n.empty,\n:scope.empty');
});

test('only the names the root carries name it', () => {
  assert.equal(namesRoot('.zone.card', card), true);
  assert.equal(namesRoot('.zone.other', card), false);
  assert.equal(namesRoot('div.card', card), false);
  assert.equal(namesRoot(':hover', card), false);
});

test(':global(x) becomes x', () => {
  assert.equal(unglobal('.brand.logo :global(svg)'), '.brand.logo svg');
  assert.equal(unglobal(':global(a:not(.b))'), 'a:not(.b)');
});

test('host rules and keyframes stay outside the scope, with their comment; media queries go inside', () => {
  const svelte = `<div class="x"></div>
<style>
  /* the host */
  :host { display: block; }
  .x { color: red; }
  @media (max-width: 760px) { .x { color: blue; } }
  @keyframes pulse { from { opacity: 1; } to { opacity: 0; } }
</style>`;
  const css = portStyle(svelte, { svelte: 'X.svelte', scope: 'div.x', root: { tag: 'div', classes: ['x'] }, children: ['.child'] });
  const scopeAt = css.indexOf('@scope (div.x) to (.child) {');
  assert.ok(css.indexOf('/* the host */') < css.indexOf(':host {'));
  assert.ok(css.indexOf(':host {') < scopeAt);
  assert.ok(css.indexOf('@keyframes pulse') < scopeAt);
  assert.match(css.slice(scopeAt), /\.x,\n\s+:scope\.x \{\n\s+color: red;/);
  assert.match(css.slice(scopeAt), /@media \(max-width: 760px\) \{\n\s+\.x,\n\s+:scope\.x \{/);
});

test('every component of the table has its Svelte source', () => {
  for (const component of COMPONENTS) {
    assert.ok(readFileSync(join(root, 'foundry-app/src/main/webui/src', component.svelte), 'utf8').length > 0, component.svelte);
  }
});
