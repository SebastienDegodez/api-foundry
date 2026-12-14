import { readFileSync } from 'node:fs';
import type { Labels } from '../shared/kernel/labels';

// The ui.* labels of a message file of Foundry (src/Foundry.Infrastructure/Resources/i18n), as GET /api/messages serves
// them: each read as a message pattern (quotes resolved, {0,choice,...} reduced to {0}), its parameters left as {0}, {1}...
// A test reads the very words Foundry writes, so that a page and what Foundry writes from the same file can be compared.
const unescape = (value: string) =>
  value.replace(/\\(u[0-9a-fA-F]{4}|.)/g, (_match, code: string) =>
    code.length === 5 ? String.fromCharCode(parseInt(code.slice(1), 16)) : ({ n: '\n', t: '\t', r: '\r' } as Record<string, string>)[code] ?? code);

function entries(text: string): Record<string, string> {
  const read: Record<string, string> = {};
  const lines = text.split(/\r?\n/);
  for (let index = 0; index < lines.length; index += 1) {
    let line = (lines[index] ?? '').replace(/^\s+/, '');
    if (!line || line.startsWith('#') || line.startsWith('!')) continue;
    while (/(^|[^\\])(\\\\)*\\$/.test(line) && index + 1 < lines.length) {
      index += 1;
      line = line.slice(0, -1) + (lines[index] ?? '').replace(/^\s+/, '');
    }
    const match = /^((?:\\.|[^=:\s\\])*)\s*[=:\s]\s*(.*)$/.exec(line);
    if (match) read[unescape(match[1] ?? '')] = unescape(match[2] ?? '');
  }
  return read;
}

function pattern(written: string): string {
  let out = '';
  for (let at = 0; at < written.length; at += 1) {
    const char = written[at];
    if (char === "'") {
      if (written[at + 1] === "'") { out += "'"; at += 1; continue; }
      const end = written.indexOf("'", at + 1);
      if (end < 0) { out += written.slice(at + 1); break; }
      out += written.slice(at + 1, end);
      at = end;
    } else if (char === '{') {
      let depth = 1;
      let end = at + 1;
      for (; end < written.length && depth > 0; end += 1) depth += written[end] === '{' ? 1 : written[end] === '}' ? -1 : 0;
      out += `{${written.slice(at + 1, end - 1).split(',')[0]?.trim() ?? ''}}`;
      at = end - 1;
    } else out += char;
  }
  return out;
}

export function messageFile(path: string): Labels {
  return Object.fromEntries(Object.entries(entries(readFileSync(path, 'utf8'))).map(([key, written]) => [key, pattern(written)]));
}
