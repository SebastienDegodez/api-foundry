import { readFileSync } from 'node:fs';
import type { Labels } from '../shared/kernel/labels';

// The ui.* labels of a message file of Foundry (src/Foundry.Infrastructure/Resources/i18n), as GET /api/messages serves
// them: each read as a message pattern (quotes resolved, {0,choice,...} reduced to {0}), its parameters left as {0}, {1}...
// A test reads the very words Foundry writes, so that a page and what Foundry writes from the same file can be compared.
const unescape = (value: string) =>
  value.replace(/\\(u[0-9a-fA-F]{4}|.)/g, (_match, code: string) =>
    code.length === 5 ? String.fromCharCode(Number.parseInt(code.slice(1), 16)) : ({ n: '\n', t: '\t', r: '\r' } as Record<string, string>)[code] ?? code);

// A line ending with an odd number of backslashes continues on the next one.
function continues(line: string): boolean {
  let slashes = 0;
  while (slashes < line.length && line.charAt(line.length - 1 - slashes) === '\\') slashes += 1;
  return slashes % 2 === 1;
}

// The key and the value of an entry: the key runs to the first unescaped `=`, `:` or white space.
function splitEntry(line: string): [string, string] | undefined {
  let end = 0;
  while (end < line.length && !'=:\\'.includes(line.charAt(end)) && !/\s/.test(line.charAt(end))) end += 1;
  while (line.charAt(end) === '\\' && end + 1 < line.length) {
    end += 2;
    while (end < line.length && !'=:\\'.includes(line.charAt(end)) && !/\s/.test(line.charAt(end))) end += 1;
  }
  let start = end;
  while (start < line.length && /\s/.test(line.charAt(start))) start += 1;
  if (line.charAt(start) === '=' || line.charAt(start) === ':') start += 1;
  else if (start === end) return undefined;
  while (start < line.length && /\s/.test(line.charAt(start))) start += 1;
  return [line.slice(0, end), line.slice(start)];
}

function entries(text: string): Record<string, string> {
  const read: Record<string, string> = {};
  const lines = text.split(/\r?\n/);
  for (let index = 0; index < lines.length; index += 1) {
    let line = (lines[index] ?? '').replace(/^\s+/, '');
    if (!line || line.startsWith('#') || line.startsWith('!')) continue;
    while (continues(line) && index + 1 < lines.length) {
      index += 1;
      line = line.slice(0, -1) + (lines[index] ?? '').replace(/^\s+/, '');
    }
    const split = splitEntry(line);
    if (split) read[unescape(split[0])] = unescape(split[1]);
  }
  return read;
}

function pattern(written: string): string {
  let out = '';
  let at = 0;
  while (at < written.length) {
    const char = written[at];
    if (char === "'") {
      if (written[at + 1] === "'") { out += "'"; at += 2; continue; }
      const end = written.indexOf("'", at + 1);
      if (end < 0) { out += written.slice(at + 1); break; }
      out += written.slice(at + 1, end);
      at = end + 1;
    } else if (char === '{') {
      let depth = 1;
      let end = at + 1;
      for (; end < written.length && depth > 0; end += 1) depth += written[end] === '{' ? 1 : written[end] === '}' ? -1 : 0;
      out += `{${written.slice(at + 1, end - 1).split(',')[0]?.trim() ?? ''}}`;
      at = end;
    } else {
      out += char;
      at += 1;
    }
  }
  return out;
}

export function messageFile(path: string): Labels {
  return Object.fromEntries(Object.entries(entries(readFileSync(path, 'utf8'))).map(([key, written]) => [key, pattern(written)]));
}
