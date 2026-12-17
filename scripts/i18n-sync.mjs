#!/usr/bin/env node
// Checks that the i18n dictionaries of the product hold the same keys, in
// the .properties bundles of the .NET host, its .resx files and the React
// dictionaries. A key present in one language and missing in another shows up
// to the user as a raw key, and nothing else catches it before then.
//
// Usage: node scripts/i18n-sync.mjs [--used <dir>]... [file...]

import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');

const PROPERTIES_DICTIONARIES = [
  'src/Foundry.Infrastructure/Resources/i18n/messages.properties',
  'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'
];

// A line ending with an odd number of backslashes continues on the next
// one; an even number is an escaped backslash and ends the entry.
function logicalLines(text) {
  const lines = [];
  let pending = null;
  for (const raw of text.split(/\r?\n/)) {
    // Leading white space of a continuation line is not part of the value.
    const line = raw.trimStart();
    const current = pending === null ? line : pending + line;
    let slashes = 0;
    while (slashes < current.length && current.charAt(current.length - 1 - slashes) === '\\') slashes += 1;
    if (slashes % 2 === 1) {
      pending = current.slice(0, -1);
    } else {
      pending = null;
      lines.push(current);
    }
  }
  if (pending !== null) {
    lines.push(pending);
  }
  return lines;
}

// The key ends at the first unescaped '=', ':' or white space, as
// the .properties format reads it; the value is irrelevant here.
export function parseProperties(text) {
  const keys = new Set();
  for (const line of logicalLines(text)) {
    if (line === '' || line.startsWith('#') || line.startsWith('!')) {
      continue;
    }
    let key = '';
    for (let index = 0; index < line.length; index++) {
      const character = line[index];
      if (character === '\\') {
        key += line[++index] ?? '';
      } else if ('=: \t'.includes(character)) {
        break;
      } else {
        key += character;
      }
    }
    keys.add(key);
  }
  return keys;
}

// Nested objects are flattened with dots, so that { ui: { a: "x" } } and
// { "ui.a": "x" } hold the same key.
export function parseJson(text) {
  const keys = new Set();
  const walk = (node, prefix) => {
    for (const [name, value] of Object.entries(node)) {
      const key = prefix ? `${prefix}.${name}` : name;
      if (value !== null && typeof value === 'object' && !Array.isArray(value)) {
        walk(value, key);
      } else {
        keys.add(key);
      }
    }
  };
  walk(JSON.parse(text), '');
  return keys;
}

export function parseResx(text) {
  const keys = new Set();
  for (const element of text.matchAll(/<data\s([^>]*)>/g)) {
    const name = /name\s*=\s*"([^"]+)"/.exec(element[1]);
    if (name) keys.add(name[1]);
  }
  return keys;
}

const byCodeUnit = (a, b) => (a < b ? -1 : a > b ? 1 : 0);

// The keys of the union that a dictionary lacks. `dictionaries` maps a name
// to its Set of keys; the result maps each name to its sorted missing keys.
export function missingKeys(dictionaries) {
  const union = new Set([...Object.values(dictionaries)].flatMap(keys => [...keys]));
  return Object.fromEntries(Object.entries(dictionaries)
    .map(([name, keys]) => [name, [...union].filter(key => !keys.has(key)).sort(byCodeUnit)]));
}

// Only literal keys: a template literal or a concatenation builds its key at
// run time, which no static scan can check, so those are left out (a key
// ending in a dot is the start of a concatenation).
export function usedKeys(source) {
  const keys = new Set();
  for (const match of source.matchAll(/\b(?:label|t)\(\s*(['"])(ui\.[^'"`$]*)\1/g)) {
    if (!match[2].endsWith('.')) {
      keys.add(match[2]);
    }
  }
  return keys;
}

function parse(file) {
  const text = readFileSync(file, 'utf8');
  if (file.endsWith('.json')) {
    return parseJson(text);
  }
  return file.endsWith('.resx') ? parseResx(text) : parseProperties(text);
}

function walk(directory, accept, found = []) {
  if (!existsSync(directory)) {
    return found;
  }
  for (const name of readdirSync(directory)) {
    if (name === 'node_modules' || name === 'bin' || name === 'obj' || name === '.git') {
      continue;
    }
    const path = join(directory, name);
    if (statSync(path).isDirectory()) {
      walk(path, accept, found);
    } else if (accept(path)) {
      found.push(path);
    }
  }
  return found;
}

// The .resx and i18n/*.json dictionaries under src/ are picked up without
// a change here.
function defaultFiles() {
  const later = walk(join(root, 'src'), path => (/[\\/]Resources[\\/][^\\/]+\.resx$/.test(path)
    || /[\\/]i18n[\\/][^\\/]+\.json$/.test(path)));
  return [...PROPERTIES_DICTIONARIES.map(file => join(root, file)), ...later];
}

export function run(argv) {
  const files = [];
  const usedDirectories = [];
  for (let index = 0; index < argv.length; index++) {
    if (argv[index] === '--used') {
      usedDirectories.push(argv[++index]);
    } else {
      files.push(argv[index]);
    }
  }
  const dictionaries = {};
  for (const file of files.length ? files : defaultFiles()) {
    dictionaries[relative(process.cwd(), resolve(file))] = parse(file);
  }
  let failed = false;
  for (const [name, keys] of Object.entries(missingKeys(dictionaries))) {
    if (keys.length) {
      failed = true;
      console.log(`${name}: ${keys.length} missing key(s)`);
      keys.forEach(key => console.log(`  ${key}`));
    } else {
      console.log(`${name}: complete`);
    }
  }
  if (usedDirectories.length) {
    const known = new Set(Object.values(dictionaries).flatMap(keys => [...keys]));
    const used = new Map();
    for (const directory of usedDirectories) {
      for (const file of walk(directory, path => /\.(ts|tsx|js)$/.test(path))) {
        for (const key of usedKeys(readFileSync(file, 'utf8'))) {
          used.set(key, used.get(key) ?? relative(process.cwd(), file));
        }
      }
    }
    const absent = [...used].filter(([key]) => !known.has(key)).sort(([a], [b]) => byCodeUnit(a, b));
    if (absent.length) {
      failed = true;
      console.log(`${absent.length} key(s) used but absent from the dictionaries`);
      absent.forEach(([key, file]) => console.log(`  ${key}  (${file})`));
    } else {
      console.log(`${used.size} used key(s), all in the dictionaries`);
    }
  }
  return failed ? 1 : 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  process.exitCode = run(process.argv.slice(2));
}
