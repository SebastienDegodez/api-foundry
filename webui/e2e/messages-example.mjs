// Writes the English labels of Foundry (every `ui.*` key of messages.properties, read as a message pattern as
// Messages.ui does) into the /api/messages example of foundry-api.yaml, between its BEGIN and END markers.
// Run: node e2e/messages-example.mjs
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const source = resolve(here, '../../src/Foundry.Infrastructure/Resources/i18n/messages.properties');
const contract = resolve(here, 'foundry-api.yaml');

const unescape = value =>
  value.replace(/\\(u[0-9a-fA-F]{4}|.)/g, (_, code) =>
    code.length === 5 ? String.fromCharCode(parseInt(code.slice(1), 16)) : ({ n: '\n', t: '\t', r: '\r' })[code] ?? code
  );

function properties(text) {
  const entries = {};
  const lines = text.split(/\r?\n/);
  for (let index = 0; index < lines.length; index += 1) {
    let line = lines[index].replace(/^\s+/, '');
    if (!line || line.startsWith('#') || line.startsWith('!')) continue;
    while (/(^|[^\\])(\\\\)*\\$/.test(line) && index + 1 < lines.length) {
      line = line.slice(0, -1) + lines[++index].replace(/^\s+/, '');
    }
    const match = line.match(/^((?:\\.|[^=:\s\\])*)\s*[=:\s]\s*(.*)$/);
    if (match) entries[unescape(match[1])] = unescape(match[2]);
  }
  return entries;
}

// A MessageFormat pattern with its parameters left as {0}, {1}...: quotes resolved, formats such as
// {0,choice,...} reduced to {0}.
function label(pattern) {
  let out = '';
  for (let at = 0; at < pattern.length; at += 1) {
    const char = pattern[at];
    if (char === "'") {
      if (pattern[at + 1] === "'") { out += "'"; at += 1; continue; }
      const end = pattern.indexOf("'", at + 1);
      if (end < 0) { out += pattern.slice(at + 1); break; }
      out += pattern.slice(at + 1, end);
      at = end;
    } else if (char === '{') {
      let depth = 1;
      let end = at + 1;
      for (; end < pattern.length && depth > 0; end += 1) depth += pattern[end] === '{' ? 1 : pattern[end] === '}' ? -1 : 0;
      out += `{${pattern.slice(at + 1, end - 1).split(',')[0].trim()}}`;
      at = end - 1;
    } else out += char;
  }
  return out;
}

const messages = Object.fromEntries(
  Object.entries(properties(readFileSync(source, 'utf8')))
    .filter(([key]) => key.startsWith('ui.'))
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([key, pattern]) => [key, label(pattern)])
);
const value = JSON.stringify({ language: 'en', messages }, null, 2)
  .split('\n')
  .map((line, index) => (index === 0 ? line : `                  ${line}`))
  .join('\n');
const yaml = readFileSync(contract, 'utf8');
const pattern = /( *# BEGIN messages[^\n]*\n)( *)value:[\s\S]*?(\n *# END messages)/;
if (!pattern.test(yaml)) throw new Error('markers not found in foundry-api.yaml');
writeFileSync(contract, yaml.replace(pattern, (_, begin, indent, end) => `${begin}${indent}value: ${value}${end}`));
console.log(`${Object.keys(messages).length} labels written to ${contract}`);
