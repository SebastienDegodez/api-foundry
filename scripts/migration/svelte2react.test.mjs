import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readdirSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { convertScreen, typeLoosely } from './svelte2react.mjs';
import { convertMarkup } from './svelte-markup.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const script = join(here, 'svelte2react.mjs');
const repo = resolve(here, '..', '..');
const overview = join(repo, 'foundry-app/src/main/webui/src/screens/Overview.svelte');

const cli = (...args) => spawnSync('node', [script, ...args], { cwd: repo, encoding: 'utf8' });
const read = (out, path) => readFileSync(join(out, path), 'utf8');

test('the Overview screen becomes a View, a ViewModel hook and their tests', () => {
  const out = mkdtempSync(join(tmpdir(), 'svelte2react-'));
  const result = cli(overview, '--out', out);
  assert.equal(result.status, 0, result.stderr);
  const folder = 'screens/overview/';
  for (const file of ['OverviewView.tsx', 'useOverviewViewModel.ts', 'OverviewView.test.tsx', 'useOverviewViewModel.test.ts']) {
    assert.ok(existsSync(join(out, folder, file)), file);
  }
  const viewModel = read(out, `${folder}useOverviewViewModel.ts`);
  assert.match(viewModel, /export function useOverviewViewModel/);
  for (const state of ['journal', 'contracts', 'traffic']) {
    assert.match(viewModel, new RegExp(`const \\[${state}, set`));
  }
  assert.match(viewModel, /from '\.\.\/\.\.\/usecases\/overview'/);
  assert.match(viewModel, /\/\/ TODO port: builtBy\(open\)/);
  assert.match(viewModel, /from onMount/);
  const view = read(out, `${folder}OverviewView.tsx`);
  assert.match(view, /ui\.overview\.waiting/);
  assert.match(view, /<section className="zone waiting" aria-labelledby="waiting-title">/);
  assert.match(result.stdout, /--lib overview/);
});

test('--lib ports a use case and its test, loosely typed', () => {
  const out = mkdtempSync(join(tmpdir(), 'svelte2react-'));
  const result = cli('--lib', 'overview', '--out', out);
  assert.equal(result.status, 0, result.stderr);
  const useCase = read(out, 'usecases/overview.ts');
  assert.match(useCase, /^\/\/ Ported from foundry-app\/src\/main\/webui\/src\/lib\/overview\.js by scripts\/migration\/svelte2react\.mjs\n/);
  assert.match(useCase, /export function builtBy\(summary: any\)/);
  assert.match(useCase, /export function pullRequests\(/);
  assert.doesNotMatch(useCase, /ts-nocheck/);
  const test = read(out, 'usecases/overview.test.ts');
  assert.match(test, /import \{ describe, expect, it \} from 'vitest';/);
  assert.match(test, /from '\.\/overview'/);
});

test('it refuses to overwrite without --force, and writes nothing in a dry run', () => {
  const out = mkdtempSync(join(tmpdir(), 'svelte2react-'));
  assert.equal(cli('--lib', 'overview', '--out', out, '--dry-run').status, 0);
  assert.equal(existsSync(join(out, 'usecases/overview.ts')), false);
  assert.equal(cli('--lib', 'overview', '--out', out).status, 0);
  const again = cli('--lib', 'overview', '--out', out);
  assert.equal(again.status, 1);
  assert.match(again.stderr, /--force/);
  assert.equal(cli('--lib', 'overview', '--out', out, '--force').status, 0);
});

test('typeLoosely types parameters but leaves strings and comments alone', () => {
  const typed = typeLoosely("export function f(a, { b }, c = 1, ...rest) {}\n// x => y\nconst g = items.map(item => 'a => b');\nconst h = (p, q) => p;");
  assert.equal(typed, "export function f(a: any, { b }: any, c: any = 1, ...rest: any[]) {}\n// x => y\nconst g = items.map((item: any) => 'a => b');\nconst h = (p: any, q: any) => p;");
});

// ------------------------------------------------------------ markup to JSX

const names = new Set(['name', 'open', 'busy', 'items', 'save', 'html', 'Child']);
const states = new Set(['name', 'open', 'busy']);
const jsx = markup => convertMarkup(markup, { names, states }).jsx.trim();

test('markup: class, for and events are renamed, expressions read the view model', () => {
  assert.equal(jsx('<label class="a" for="n" onclick={save}>x</label>'), '<label className="a" htmlFor="n" onClick={vm.save}>x</label>');
  assert.match(jsx('<button on:click={save}>x</button>'), /onClick=\{vm\.save\}/);
  assert.match(jsx('<input onkeydown={save} tabindex="-1">'), /onKeyDown=\{vm\.save\} tabIndex=\{-1\} \/>/);
  assert.match(jsx('<p title={label(\'ui.x\', name)}>{label(\'ui.y\')}</p>'), /title=\{label\('ui\.x', vm\.name\)\}>\{label\('ui\.y'\)\}<\/p>/);
});

test('markup: bind:value and bind:checked become a value and an onChange calling the setter', () => {
  const text = jsx('<input bind:value={name}><input type="checkbox" bind:checked={open}>');
  assert.match(text, /<input value=\{vm\.name\} onChange=\{event => vm\.setName\(event\.target\.value\)\} \/>/);
  assert.match(text, /checked=\{vm\.open\} onChange=\{event => vm\.setOpen\(event\.target\.checked\)\}/);
  const both = jsx('<select bind:value={name} onchange={() => (open = null)}></select>');
  assert.match(both, /onChange=\{event => \{ vm\.setName\(event\.target\.value\); \(\(\) => \(vm\.setOpen\(null\)\)\)\(event\); \}\}/);
});

test('markup: class: directives and style: directives are merged with class and style', () => {
  assert.match(jsx('<div class="a {name}" class:on={open}></div>'), /className=\{`a \$\{vm\.name\}\$\{vm\.open \? ' on' : ''\}`\}/);
  assert.match(jsx('<div class:on={open} class:off></div>'), /className=\{`\$\{vm\.open \? ' on' : ''\}\$\{off \? ' off' : ''\}`\.trim\(\)\}/);
  assert.match(jsx('<div style="color: red; background-color: blue" style:width={busy}></div>'),
    /style=\{\{ color: "red", backgroundColor: "blue", width: vm\.busy \}\}/);
});

test('markup: {#if}, {:else if}, {:else} become ternaries', () => {
  const text = jsx('<div>{#if open}<p>A</p>{:else if busy}<p>B</p>{:else}<p>C</p>{/if}{#if name}<i>x</i>{/if}</div>');
  assert.match(text, /\{vm\.open \? \(\n\s+<p>A<\/p>\n\s+\) : vm\.busy \? \(\n\s+<p>B<\/p>\n\s+\) : \(\n\s+<p>C<\/p>\n\s+\)\}/);
  assert.match(text, /\{vm\.name \? \(\n\s+<i>x<\/i>\n\s+\) : null\}/);
});

test('markup: {#each} becomes a map with a key, on the root element or a Fragment', () => {
  assert.match(jsx('<ul>{#each items as item, i (item.id)}<li>{item.name}</li>{/each}</ul>'),
    /\{vm\.items\.map\(\(item, i\) => \(\n\s+<li key=\{item\.id\}>\{item\.name\}<\/li>\n\s+\)\)\}/);
  assert.match(jsx('<ul>{#each items as item}<li>a</li><li>b</li>{/each}</ul>'), /<Fragment key=\{index\}>/);
  assert.equal(convertMarkup('<ul>{#each items as item}<li>a</li><li>b</li>{/each}</ul>', { names }).fragment, true);
  assert.match(jsx('<ul>{#each items as item}<li>a</li>{:else}<li>none</li>{/each}</ul>'), /vm\.items\.length === 0 \? \(/);
});

test('markup: {@html}, {#await} and the other blocks stay visible as TODO comments', () => {
  assert.match(jsx('<div>{@html html}</div>'), /\{\/\* TODO port: check that this HTML is sanitized[^]*dangerouslySetInnerHTML=\{\{ __html: vm\.html \}\}/);
  const awaited = jsx('<div>{#await promise}<i>wait</i>{:then value}{value}{:catch e}<b>{e}</b>{/await}</div>');
  assert.match(awaited, /TODO port: \{#await promise\}/);
  assert.match(awaited, /<i>wait<\/i>/);
  assert.match(awaited, /\{value\}/);
  assert.doesNotMatch(awaited, /vm\.value/);
  assert.match(jsx('<div>{@const total = 1 + 2}<p>{total}</p></div>'), /TODO port: \{@const total = 1 \+ 2\}[^]*<p>\{total\}<\/p>/);
  assert.match(jsx('<div>{#key name}<p>k</p>{/key}</div>'), /TODO port: \{#key name\}[^]*<p>k<\/p>/);
  assert.match(jsx('<div>{#snippet row(x)}<p>{x}</p>{/snippet}</div>'), /TODO port: \{#snippet row\(x\)\}[^]*<p>\{x\}<\/p>/);
});

test('markup: components, svelte: elements, void elements and unsupported directives', () => {
  const converted = convertMarkup('<div><Child a={name} class="c" on:save={save} /><br><img src="a.png"><svelte:window onkeydown={save} /><input bind:this={el} use:focus></div>', { names, states });
  assert.deepEqual(converted.components, ['Child']);
  assert.match(converted.jsx, /<Child a=\{vm\.name\} className="c" \/\* TODO port: component event[^*]*\*\/ \/>/);
  assert.match(converted.jsx, /<br \/>/);
  assert.match(converted.jsx, /<img src="a\.png" \/>/);
  assert.match(converted.jsx, /\{\/\* TODO port: <svelte:window onkeydown=\{save\}> \*\/\}/);
  assert.match(converted.jsx, /\/\* TODO port: bind:this=\{el\} \*\/ \/\* TODO port: use:focus \*\//);
  assert.match(jsx('<button on:click|preventDefault={save}>x</button>'), /TODO port: event modifier \|preventDefault/);
});

test('markup: locals shadow the view model, assignments call setters, comments survive', () => {
  assert.match(jsx('<ul>{#each items as name}<li>{name}</li>{/each}</ul>'), /<li key=\{index\}>\{name\}<\/li>/);
  assert.match(jsx('<button onclick={() => { open = !open; busy += 1; }}>x</button>'), /vm\.setOpen\(!vm\.open\); vm\.setBusy\(vm\.busy \+ 1\)/);
  assert.match(jsx('<div>{items.map(x => x.name)}</div>'), /\{vm\.items\.map\(x => x\.name\)\}/);
  assert.match(jsx('<div><!-- note --><!-- svelte-ignore a11y_x --><p>a</p></div>'), /\{\/\* note \*\/\}[^]*<p>a<\/p>/);
  assert.doesNotMatch(jsx('<div><!-- svelte-ignore a11y_x --><p>a</p></div>'), /svelte-ignore/);
});

test('the generated View of a screen takes the view model and converts its markup', () => {
  const converted = convertScreen(readFileSync(overview, 'utf8'), 'Overview');
  const view = converted.files['screens/overview/OverviewView.tsx'];
  assert.match(view, /export type OverviewViewProps = \{ viewModel: OverviewViewModel \};/);
  assert.match(view, /export function OverviewView\(\{ viewModel: vm \}: OverviewViewProps\)/);
  assert.match(view, /const \{ label \} = vm;/);
  assert.match(view, /className="/);
  assert.doesNotMatch(view, /\sclass=/);
});

// Every screen of the Svelte front: the View must at least parse as TSX.
const webuiModules = join(repo, 'webui/node_modules/typescript');
const screens = join(repo, 'foundry-app/src/main/webui/src/screens');

test('every Svelte screen gives a View that parses as TSX', { skip: existsSync(webuiModules) ? false : 'webui/node_modules is absent (run npm ci in webui/)' }, () => {
  const ts = createRequire(join(repo, 'webui/package.json'))('typescript');
  const files = readdirSync(screens).filter(file => file.endsWith('.svelte'));
  assert.ok(files.length >= 10, 'screens found');
  for (const file of files) {
    const screen = join(screens, file);
    const dry = cli(screen, '--out', mkdtempSync(join(tmpdir(), 'svelte2react-')), '--dry-run');
    assert.equal(dry.status, 0, `${file}: ${dry.stderr}`);
    const name = file.replace(/\.svelte$/, '');
    const view = Object.entries(convertScreen(readFileSync(screen, 'utf8'), name).files).find(([path]) => path.endsWith('View.tsx'))[1];
    const result = ts.transpileModule(view, { fileName: `${name}View.tsx`, reportDiagnostics: true, compilerOptions: { jsx: ts.JsxEmit.ReactJSX } });
    const problems = (result.diagnostics ?? []).map(diagnostic => `${diagnostic.start}: ${ts.flattenDiagnosticMessageText(diagnostic.messageText, '\n')}`);
    assert.deepEqual(problems, [], `${file} does not parse`);
  }
});
