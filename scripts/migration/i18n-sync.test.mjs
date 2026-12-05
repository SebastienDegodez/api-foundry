import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { missingKeys, parseJson, parseProperties, parseResx, usedKeys } from './i18n-sync.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const script = join(here, 'i18n-sync.mjs');
const repo = resolve(here, '..', '..');

test('parseProperties reads keys, skips comments and joins continuation lines', () => {
  const keys = parseProperties([
    '# a comment',
    '! another one',
    'a.b=value',
    'c.d : long \\',
    '   continued value',
    'e\\=f=escaped',
    'g h',
    'trailing=one\\\\',
    'after=x'
  ].join('\n'));
  assert.deepEqual([...keys].sort(), ['a.b', 'after', 'c.d', 'e=f', 'g', 'trailing']);
});

test('parseJson flattens nested objects with dots', () => {
  assert.deepEqual([...parseJson('{"ui":{"a":"x","b":{"c":"y"}},"flat.key":"z"}')].sort(),
    ['flat.key', 'ui.a', 'ui.b.c']);
});

test('parseResx reads the data names', () => {
  const keys = parseResx('<root><data name="ui.a" xml:space="preserve"><value>x</value></data><data name="ui.b"><value/></data></root>');
  assert.deepEqual([...keys].sort(), ['ui.a', 'ui.b']);
});

test('missingKeys compares each dictionary with the union', () => {
  assert.deepEqual(missingKeys({ en: new Set(['a', 'b']), fr: new Set(['a']) }), { en: [], fr: ['b'] });
});

test('usedKeys keeps literal keys and ignores dynamic ones', () => {
  const keys = usedKeys("label('ui.a') label(\"ui.b\", 3) t('ui.c') label(`ui.d.${x}`) label('ui.e.' + x) split('ui.f')");
  assert.deepEqual([...keys].sort(), ['ui.a', 'ui.b', 'ui.c']);
});

test('the Java dictionaries of the repository hold the same keys', () => {
  const result = spawnSync('node', [script], { cwd: repo, encoding: 'utf8' });
  assert.equal(result.status, 0, result.stdout);
});

test('a key missing from one file is reported with exit code 1', () => {
  const directory = mkdtempSync(join(tmpdir(), 'i18n-sync-'));
  const english = join(directory, 'messages.properties');
  const french = join(directory, 'messages_fr.properties');
  writeFileSync(english, 'ui.a=A\nui.b=B\n');
  writeFileSync(french, 'ui.a=A\n');
  const result = spawnSync('node', [script, english, french], { encoding: 'utf8' });
  assert.equal(result.status, 1);
  assert.match(result.stdout, /1 missing key/);
  assert.match(result.stdout, /ui\.b/);
});

test('--used reports a key used but absent', () => {
  const directory = mkdtempSync(join(tmpdir(), 'i18n-sync-'));
  const dictionary = join(directory, 'messages.properties');
  writeFileSync(dictionary, 'ui.a=A\n');
  writeFileSync(join(directory, 'Screen.svelte'), "<p>{label('ui.a')}{label('ui.nope')}</p>");
  const result = spawnSync('node', [script, '--used', directory, dictionary], { encoding: 'utf8' });
  assert.equal(result.status, 1);
  assert.match(result.stdout, /ui\.nope/);
});
