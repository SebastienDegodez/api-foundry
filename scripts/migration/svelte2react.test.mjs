import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { typeLoosely } from './svelte2react.mjs';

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
