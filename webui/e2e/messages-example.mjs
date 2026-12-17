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
    code.length === 5 ? String.fromCharCode(Number.parseInt(code.slice(1), 16)) : ({ n: '\n', t: '\t', r: '\r' })[code] ?? code
  );

// A line ending with an odd number of backslashes continues on the next one.
function continues(line) {
  let slashes = 0;
  while (slashes < line.length && line.charAt(line.length - 1 - slashes) === '\\') slashes += 1;
  return slashes % 2 === 1;
}

// The key and the value of an entry: the key runs to the first unescaped `=`, `:` or white space.
function splitEntry(line) {
  const stops = char => '=:\\'.includes(char) || /\s/.test(char);
  let end = 0;
  while (end < line.length && !stops(line.charAt(end))) end += 1;
  while (line.charAt(end) === '\\' && end + 1 < line.length) {
    end += 2;
    while (end < line.length && !stops(line.charAt(end))) end += 1;
  }
  let start = end;
  while (start < line.length && /\s/.test(line.charAt(start))) start += 1;
  if (line.charAt(start) === '=' || line.charAt(start) === ':') start += 1;
  else if (start === end) return undefined;
  while (start < line.length && /\s/.test(line.charAt(start))) start += 1;
  return [line.slice(0, end), line.slice(start)];
}

function properties(text) {
  const entries = {};
  const lines = text.split(/\r?\n/);
  for (let index = 0; index < lines.length; index += 1) {
    let line = lines[index].replace(/^\s+/, '');
    if (!line || line.startsWith('#') || line.startsWith('!')) continue;
    while (continues(line) && index + 1 < lines.length) {
      line = line.slice(0, -1) + lines[++index].replace(/^\s+/, '');
    }
    const split = splitEntry(line);
    if (split) entries[unescape(split[0])] = unescape(split[1]);
  }
  return entries;
}

// A MessageFormat pattern with its parameters left as {0}, {1}...: quotes resolved, formats such as
// {0,choice,...} reduced to {0}.
function label(pattern) {
  let out = '';
  let at = 0;
  while (at < pattern.length) {
    const char = pattern[at];
    if (char === "'") {
      if (pattern[at + 1] === "'") { out += "'"; at += 2; continue; }
      const end = pattern.indexOf("'", at + 1);
      if (end < 0) { out += pattern.slice(at + 1); break; }
      out += pattern.slice(at + 1, end);
      at = end + 1;
    } else if (char === '{') {
      let depth = 1;
      let end = at + 1;
      for (; end < pattern.length && depth > 0; end += 1) depth += pattern[end] === '{' ? 1 : pattern[end] === '}' ? -1 : 0;
      out += `{${pattern.slice(at + 1, end - 1).split(',')[0].trim()}}`;
      at = end;
    } else {
      out += char;
      at += 1;
    }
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
const yamlLines = yaml.split('\n');
const begin = yamlLines.findIndex(line => line.trimStart().startsWith('# BEGIN messages'));
const valueLine = yamlLines[begin + 1] ?? '';
const end = begin < 0 ? -1 : yamlLines.findIndex((line, at) => at > begin + 1 && line.trimStart().startsWith('# END messages'));
if (begin < 0 || end < 0 || !valueLine.trimStart().startsWith('value:')) throw new Error('markers not found in foundry-api.yaml');
const indent = valueLine.slice(0, valueLine.length - valueLine.trimStart().length);
writeFileSync(contract, [...yamlLines.slice(0, begin + 1), `${indent}value: ${value}`, ...yamlLines.slice(end)].join('\n'));
console.log(`${Object.keys(messages).length} labels written to ${contract}`);
