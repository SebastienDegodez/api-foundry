#!/usr/bin/env node
// Ports the scoped <style> of a Svelte component to a CSS file beside its React counterpart, deterministically.
//
// Svelte scopes a component's style to the elements the component writes, never its children's. The React web
// component holds every screen in one shadow root, so the same rules are wrapped in a native `@scope` block: the upper
// bound is the component's root element, the lower bounds are the roots of the components it renders. `:global(x)`
// becomes `x`; `:host` rules and `@keyframes` stay outside the scope. A selector whose first compound names the root
// itself (`.card`, `.standalone .top-bar`) also gets a `:scope` form, since `@scope` never matches its root otherwise.
//
// node scripts/migration/svelte-styles.mjs [--src <svelte src>] [--out webui/src] [--check]
//   writes every file of the table below; --check fails when one differs from what the script would write.

import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const SELF = 'scripts/migration/svelte-styles.mjs';

// What each Svelte component becomes: the CSS file beside its React view, the root it is scoped to (selector, and the
// tag, id and classes the root element carries) and the roots of the components it renders.
// ContractCoverage writes no root of its own: its table and lines sit in the Overview's zone or the Divergences' card.
const CONTRACT_COVERAGE = ['.contract-traffic > table.coverage-table', '.contract-traffic > p.omitted', '.contract-traffic > p.empty',
  '#contract-coverage .scroll > *'];
const CONTRACT_COVERAGE_ROOTS = [{ tag: 'table', classes: ['coverage-table'] }, { tag: 'p', classes: ['omitted', 'more'] },
  { tag: 'p', classes: ['empty'] }];
export const COMPONENTS = [
  { svelte: 'MicrocksFoundry.svelte', css: 'app/App.css', scope: '.foundry', root: { tag: 'div', classes: ['foundry', 'standalone'] },
    children: ['.navigation', '.search', 'main > section', 'main > div > section'] },
  { svelte: 'screens/shell/Navigation.svelte', css: 'screens/navigation/NavigationView.css', scope: 'nav.navigation',
    root: { tag: 'nav', classes: ['navigation', 'grouped'] } },
  { svelte: 'screens/shell/Search.svelte', css: 'screens/search/SearchView.css', scope: 'div.search', root: { tag: 'div', classes: ['search'] } },
  { svelte: 'screens/Onboarding.svelte', css: 'screens/onboarding/OnboardingView.css', scope: 'section.onboarding',
    root: { tag: 'section', classes: ['onboarding'] } },
  { svelte: 'screens/Overview.svelte', css: 'screens/overview/OverviewView.css', scope: 'section.overview',
    root: { tag: 'section', classes: ['overview'] }, children: ['section.zone.coverage', 'section.zone.operations', ...CONTRACT_COVERAGE.slice(0, 3)] },
  { svelte: 'screens/overview/Coverage.svelte', css: 'screens/overview/Coverage.css', scope: 'section.zone.coverage',
    root: { tag: 'section', classes: ['zone', 'coverage'] } },
  { svelte: 'screens/overview/OperationCoverage.svelte', css: 'screens/overview/OperationCoverage.css', scope: 'section.zone.operations',
    root: { tag: 'section', classes: ['zone', 'operations'] } },
  { svelte: 'screens/divergences/ContractCoverage.svelte', css: 'screens/divergences/ContractCoverageView.css',
    scope: CONTRACT_COVERAGE.join(', '), root: CONTRACT_COVERAGE_ROOTS },
  { svelte: 'screens/Generate.svelte', css: 'screens/generate/GenerateView.css', scope: 'section.generate',
    root: { tag: 'section', classes: ['generate'] } },
  { svelte: 'screens/Review.svelte', css: 'screens/review/ReviewView.css', scope: 'section.review', root: { tag: 'section', classes: ['review'] } },
  { svelte: 'screens/Preview.svelte', css: 'screens/preview/PreviewView.css', scope: '#preview', root: { tag: 'section', id: 'preview', classes: ['preview'] } },
  { svelte: 'screens/Workflows.svelte', css: 'screens/workflows/WorkflowsView.css', scope: '#workflows',
    root: { tag: 'section', id: 'workflows', classes: ['workflows'] } },
  { svelte: 'screens/Divergences.svelte', css: 'screens/divergences/DivergencesView.css', scope: '#divergences',
    root: { tag: 'section', id: 'divergences', classes: ['divergences'] }, children: ['#who-is-right', '#correction', '#differences', CONTRACT_COVERAGE[3]] },
  { svelte: 'screens/divergences/FollowUp.svelte', css: 'screens/divergences/FollowUpView.css', scope: '#who-is-right',
    root: { tag: 'section', id: 'who-is-right', classes: ['who-is-right'] } },
  { svelte: 'screens/Audit.svelte', css: 'screens/audit/AuditView.css', scope: '#audit', root: { tag: 'section', id: 'audit', classes: ['audit'] },
    children: ['#correction'] },
  { svelte: 'screens/AuditCorrection.svelte', css: 'screens/correction/AuditCorrectionView.css', scope: '#correction',
    root: { tag: 'section', id: 'correction', classes: ['correction'] }, children: ['#differences'] },
  { svelte: 'screens/CompatibilityDifferences.svelte', css: 'screens/correction/CompatibilityDifferencesView.css', scope: '#differences',
    root: { tag: 'section', id: 'differences', classes: ['differences'] } },
  { svelte: 'screens/Sources.svelte', css: 'screens/sources/SourcesView.css', scope: '#sources', root: { tag: 'section', id: 'sources', classes: ['sources'] },
    children: ['#path-patterns', '#source-contracts'] },
  { svelte: 'screens/PathPatterns.svelte', css: 'screens/sources/PathPatternsView.css', scope: '#path-patterns',
    root: { tag: 'section', id: 'path-patterns', classes: ['zone', 'card'] } },
  { svelte: 'screens/SourceContracts.svelte', css: 'screens/sources/SourceContractsView.css', scope: '#source-contracts',
    root: { tag: 'section', id: 'source-contracts', classes: ['zone', 'card'] } },
  { svelte: 'screens/Context.svelte', css: 'screens/context/ContextView.css', scope: '#context', root: { tag: 'section', id: 'context', classes: ['context'] } },
  { svelte: 'screens/Settings.svelte', css: 'screens/settings/SettingsView.css', scope: '#settings',
    root: { tag: 'section', id: 'settings', classes: ['settings'] } },
  { svelte: 'screens/Admin.svelte', css: 'screens/admin/AdminView.css', scope: '#administration',
    root: { tag: 'section', id: 'administration', classes: ['administration'] } }
];

// The text of the <style> block of a Svelte component, without the tags.
export function styleOf(svelte) {
  const found = /<style[^>]*>([\s\S]*?)<\/style>/.exec(svelte);
  return found ? found[1] : '';
}

// The top-level blocks of a sheet: { comment } or { prelude, body } (body without its braces), in order.
export function blocks(css) {
  const out = [];
  let index = 0;
  while (index < css.length) {
    if (/\s/.test(css[index])) {
      index++;
      continue;
    }
    if (css.startsWith('/*', index)) {
      const end = css.indexOf('*/', index + 2);
      const stop = end < 0 ? css.length : end + 2;
      out.push({ comment: css.slice(index, stop) });
      index = stop;
      continue;
    }
    const open = findOutside(css, '{', index);
    if (open < 0) {
      break;
    }
    const close = matching(css, open);
    out.push({ prelude: css.slice(index, open).trim(), body: css.slice(open + 1, close) });
    index = close + 1;
  }
  return out;
}

function findOutside(css, wanted, from) {
  let quote = null;
  for (let index = from; index < css.length; index++) {
    const char = css[index];
    if (quote) {
      if (char === '\\') index++;
      else if (char === quote) quote = null;
    } else if (char === '"' || char === "'") quote = char;
    else if (css.startsWith('/*', index)) index = css.indexOf('*/', index + 2) + 1;
    else if (char === wanted) return index;
  }
  return -1;
}

function matching(css, open) {
  let depth = 0;
  let quote = null;
  for (let index = open; index < css.length; index++) {
    const char = css[index];
    if (quote) {
      if (char === '\\') index++;
      else if (char === quote) quote = null;
    } else if (char === '"' || char === "'") quote = char;
    else if (css.startsWith('/*', index)) index = css.indexOf('*/', index + 2) + 1;
    else if (char === '{') depth++;
    else if (char === '}' && --depth === 0) return index;
  }
  return css.length;
}

// Splits at the commas outside parentheses.
export function splitList(text) {
  const parts = [];
  let depth = 0;
  let start = 0;
  for (let index = 0; index < text.length; index++) {
    const char = text[index];
    if (char === '(' || char === '[') depth++;
    else if (char === ')' || char === ']') depth--;
    else if (char === ',' && depth === 0) {
      parts.push(text.slice(start, index).trim());
      start = index + 1;
    }
  }
  parts.push(text.slice(start).trim());
  return parts.filter(Boolean);
}

// `:global(x)` becomes `x`, parentheses balanced.
export function unglobal(selector) {
  let out = selector;
  for (let at = out.indexOf(':global('); at >= 0; at = out.indexOf(':global(')) {
    let depth = 0;
    let end = at + ':global'.length;
    for (; end < out.length; end++) {
      if (out[end] === '(') depth++;
      else if (out[end] === ')' && --depth === 0) break;
    }
    out = out.slice(0, at) + out.slice(at + ':global('.length, end) + out.slice(end + 1);
  }
  return out;
}

// The first compound selector and the rest (with its leading combinator).
function firstCompound(selector) {
  let depth = 0;
  for (let index = 0; index < selector.length; index++) {
    const char = selector[index];
    if (char === '(' || char === '[') depth++;
    else if (char === ')' || char === ']') depth--;
    else if (depth === 0 && /[\s>+~]/.test(char)) return [selector.slice(0, index), selector.slice(index)];
  }
  return [selector, ''];
}

// Whether every tag, id and class of the compound (pseudo-classes aside) is one the root carries (one of the roots, for a
// component that writes several).
export function namesRoot(compound, rootElement) {
  if (Array.isArray(rootElement)) return rootElement.some(one => namesRoot(compound, one));
  const plain = compound.replace(/::?[\w-]+(\([^)]*\))?/g, '').replace(/\[[^\]]*\]/g, '');
  if (!plain) return false;
  const tag = /^[a-z][\w-]*/i.exec(plain)?.[0];
  const ids = [...plain.matchAll(/#([\w-]+)/g)].map(found => found[1]);
  const classes = [...plain.matchAll(/\.([\w-]+)/g)].map(found => found[1]);
  if (!tag && ids.length === 0 && classes.length === 0) return false;
  return (!tag || tag === rootElement.tag) && ids.every(id => id === rootElement.id)
    && classes.every(name => rootElement.classes.includes(name));
}

// The selector list of a rule inside the scope: each selector as written, plus its `:scope` form when it may start at
// the root.
export function scopedSelectors(prelude, rootElement) {
  return splitList(unglobal(prelude)).flatMap(selector => {
    const [first, rest] = firstCompound(selector);
    if (!namesRoot(first, rootElement)) return [selector];
    // A type selector comes first: `section.zone` becomes `section:scope.zone`.
    const tag = /^[a-z][\w-]*/i.exec(first)?.[0] ?? '';
    return [selector, `${tag}:scope${first.slice(tag.length)}${rest}`];
  }).join(',\n');
}

function indent(text, by) {
  return text.split('\n').map(line => (line.trim() ? by + line : '')).join('\n');
}

function rewriteBody(body, rootElement, by) {
  return blocks(body).map(block => {
    if (block.comment) return indent(block.comment, by);
    if (block.prelude.startsWith('@')) {
      return `${by}${block.prelude} {\n${rewriteBody(block.body, rootElement, by + '  ')}\n${by}}`;
    }
    return `${indent(scopedSelectors(block.prelude, rootElement), by)} {\n${indent(declarations(block.body), by + '  ')}\n${by}}`;
  }).join('\n');
}

function declarations(body) {
  return body.split('\n').map(line => line.trim()).filter(Boolean).join('\n');
}

// The CSS file of one component.
export function portStyle(svelte, component) {
  const outside = [];
  const inside = [];
  let comments = [];
  for (const block of blocks(styleOf(svelte))) {
    if (block.comment) {
      comments.push(block);
      continue;
    }
    const hostRule = splitList(block.prelude).every(selector => selector.startsWith(':host'));
    // A comment goes with the rule it introduces.
    (hostRule || block.prelude.startsWith('@keyframes') ? outside : inside).push(...comments, block);
    comments = [];
  }
  inside.push(...comments);
  const lower = component.children?.length ? ` to (${component.children.join(', ')})` : '';
  const header = `/* Generated by ${SELF} from ${component.svelte}; edit freely once ported. */`;
  const head = outside.map(block => block.comment ?? `${block.prelude} {\n${indent(declarations(block.body), '  ')}\n}`).join('\n');
  const scoped = `@scope (${component.scope})${lower} {\n${rewriteBody(inside.map(write).join('\n'), component.root, '  ')}\n}`;
  return [header, head, scoped].filter(Boolean).join('\n') + '\n';
}

function write(block) {
  return block.comment ?? `${block.prelude} {${block.body}}`;
}

function main(argv) {
  const option = name => {
    const at = argv.indexOf(name);
    return at >= 0 ? argv[at + 1] : undefined;
  };
  const src = resolve(root, option('--src') ?? 'foundry-app/src/main/webui/src');
  const out = resolve(root, option('--out') ?? 'webui/src');
  const check = argv.includes('--check');
  let stale = 0;
  for (const component of COMPONENTS) {
    const css = portStyle(readFileSync(join(src, component.svelte), 'utf8'), component);
    const target = join(out, component.css);
    if (check) {
      let current = '';
      try { current = readFileSync(target, 'utf8'); } catch { /* missing */ }
      if (current !== css) {
        stale++;
        console.log(`differs: ${component.css}`);
      }
    } else {
      writeFileSync(target, css);
      console.log(`wrote ${component.css}`);
    }
  }
  if (stale) process.exitCode = 1;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2));
}
