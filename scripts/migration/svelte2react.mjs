#!/usr/bin/env node
// Helps the Svelte 5 -> React migration of the web front, deterministically
// (regexes and bracket matching, no AI): any pattern the migration repeats
// twice belongs in a script like this one.
//
// Screen: node scripts/migration/svelte2react.mjs <Screen.svelte> [--out webui/src] [--dry-run] [--force]
//   writes the skeleton of the React screen: View (no logic), ViewModel hook
//   (state and use cases) and their tests. Everything it cannot port is kept
//   as a `TODO port` comment holding the original, so no behaviour is lost
//   silently.
// Use cases: node scripts/migration/svelte2react.mjs --lib <module> [--src <svelte src>] [--out webui/src] [--dry-run] [--force]
//   ports lib/<module>.js and its .test.js to usecases/<module>.ts and
//   .test.ts, mechanically: same code, typed loosely.
//
// It never overwrites a file without --force.

import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
const DEFAULT_SRC = 'foundry-app/src/main/webui/src';
const SELF = 'scripts/migration/svelte2react.mjs';

// ---------------------------------------------------------------- scanning

// Copy of the source where comments and the text of strings are blanked
// (same length, same line breaks), so that brackets and keywords can be
// searched without being fooled by a '{' in a string or a word in a comment.
// Expressions inside ${...} of a template literal stay visible.
export function mask(source) {
  const out = [...source];
  const blank = (from, to) => {
    for (let index = from; index < to; index++) {
      if (out[index] !== '\n') {
        out[index] = ' ';
      }
    }
  };
  function code(start, nested) {
    let index = start;
    let depth = 0;
    while (index < source.length) {
      const character = source[index];
      const next = source[index + 1];
      if (character === '/' && next === '/') {
        const end = source.indexOf('\n', index);
        const stop = end < 0 ? source.length : end;
        blank(index, stop);
        index = stop;
      } else if (character === '/' && next === '*') {
        const end = source.indexOf('*/', index + 2);
        const stop = end < 0 ? source.length : end + 2;
        blank(index, stop);
        index = stop;
      } else if (character === "'" || character === '"') {
        let end = index + 1;
        while (end < source.length && source[end] !== character) {
          end += source[end] === '\\' ? 2 : 1;
        }
        blank(index + 1, end);
        index = end + 1;
      } else if (character === '`') {
        index = template(index);
      } else {
        if (nested && character === '{') {
          depth++;
        } else if (nested && character === '}') {
          if (depth === 0) {
            return index;
          }
          depth--;
        }
        index++;
      }
    }
    return index;
  }
  function template(start) {
    let index = start + 1;
    let textFrom = index;
    while (index < source.length && source[index] !== '`') {
      if (source[index] === '\\') {
        index += 2;
      } else if (source[index] === '$' && source[index + 1] === '{') {
        blank(textFrom, index + 2);
        index = code(index + 2, true);
        textFrom = index;
        index++;
      } else {
        index++;
      }
    }
    blank(textFrom, index);
    return index + 1;
  }
  code(0, false);
  return out.join('');
}

// Index of the bracket closing the one at `open`, searched in masked text.
function closing(masked, open) {
  const pairs = { '(': ')', '{': '}', '[': ']' };
  const opener = masked[open];
  let depth = 0;
  for (let index = open; index < masked.length; index++) {
    if (masked[index] === opener) {
      depth++;
    } else if (masked[index] === pairs[opener] && --depth === 0) {
      return index;
    }
  }
  return -1;
}

function opening(masked, close) {
  const pairs = { ')': '(', '}': '{', ']': '[' };
  const closer = masked[close];
  let depth = 0;
  for (let index = close; index >= 0; index--) {
    if (masked[index] === closer) {
      depth++;
    } else if (masked[index] === pairs[closer] && --depth === 0) {
      return index;
    }
  }
  return -1;
}

// Splits at the commas that are not inside a bracket; returns [from, to) pairs.
function splitTopLevel(masked) {
  const parts = [];
  let depth = 0;
  let from = 0;
  for (let index = 0; index < masked.length; index++) {
    if ('([{'.includes(masked[index])) {
      depth++;
    } else if (')]}'.includes(masked[index])) {
      depth--;
    } else if (masked[index] === ',' && depth === 0) {
      parts.push([from, index]);
      from = index + 1;
    }
  }
  parts.push([from, masked.length]);
  return parts;
}

const kebab = name => name.replace(/([a-z0-9])([A-Z])/g, '$1-$2').toLowerCase();
const collapsed = text => text.replace(/\s+/g, ' ').trim();

function dedent(text) {
  const lines = text.replace(/^\s*\n/, '').replace(/\s+$/, '').split('\n');
  const indent = Math.min(...lines.filter(line => line.trim()).map(line => line.match(/^ */)[0].length), Infinity);
  return lines.map(line => line.slice(Number.isFinite(indent) ? indent : 0));
}

const asComment = (text, indent, prefix = '//   ') => dedent(text)
  .map(line => `${indent}${prefix}${line}`.trimEnd()).join('\n');

// ------------------------------------------------------- loose typing (lib)

// `a, b = 1, { c }, ...rest` becomes `a: any, b: any = 1, { c }: any, ...rest: any[]`:
// a parameter without type is an error under noImplicitAny, and the use case
// is ported as it is, not rewritten.
function annotateParameters(list) {
  const masked = mask(list);
  return splitTopLevel(masked).map(([from, to]) => {
    const text = list.slice(from, to);
    const blank = masked.slice(from, to);
    const lead = text.match(/^\s*/)[0];
    const body = text.slice(lead.length);
    const trail = body.match(/\s*$/)[0];
    const core = body.slice(0, body.length - trail.length);
    if (core === '') {
      return text;
    }
    if (core.startsWith('...')) {
      return `${lead}${core}: any[]${trail}`;
    }
    if (/^[\w$]+$/.test(core)) {
      return `${lead}${core}: any${trail}`;
    }
    const withDefault = core.match(/^([\w$]+)(\s*=[\s\S]*)$/);
    if (withDefault) {
      return `${lead}${withDefault[1]}: any${withDefault[2]}${trail}`;
    }
    if ('{['.includes(core[0])) {
      const end = closing(blank.slice(lead.length), 0) + 1;
      return `${lead}${core.slice(0, end)}: any${core.slice(end)}${trail}`;
    }
    return text;
  }).join(',');
}

const NOT_METHODS = new Set(['if', 'for', 'while', 'switch', 'catch', 'function', 'return', 'with', 'else', 'do', 'try']);

export function typeLoosely(source) {
  const masked = mask(source);
  const edits = [];
  const parameterList = (open, close) => edits.push({
    from: open + 1,
    to: close,
    text: annotateParameters(source.slice(open + 1, close))
  });
  for (const match of masked.matchAll(/\bfunction\b\s*\*?\s*[\w$]*\s*\(/g)) {
    const open = match.index + match[0].length - 1;
    parameterList(open, closing(masked, open));
  }
  for (const match of masked.matchAll(/^[ \t]*(?:static\s+)?(?:async\s+)?(?:get\s+|set\s+)?([\w$]+)\s*\(/gm)) {
    const open = match.index + match[0].length - 1;
    const close = closing(masked, open);
    if (!NOT_METHODS.has(match[1]) && /^\s*\{/.test(masked.slice(close + 1, close + 20))) {
      parameterList(open, close);
    }
  }
  for (const match of masked.matchAll(/=>/g)) {
    const before = masked.slice(0, match.index).replace(/\s+$/, '');
    if (before.endsWith(')')) {
      parameterList(opening(masked, before.length - 1), before.length - 1);
    } else {
      const name = before.match(/[\w$]+$/);
      if (name) {
        edits.push({ from: before.length - name[0].length, to: before.length, text: `(${name[0]}: any)` });
      }
    }
  }
  // Nested edits would corrupt each other: keep the outermost, left to right.
  edits.sort((first, second) => first.from - second.from || second.to - first.to);
  let result = '';
  let cursor = 0;
  for (const edit of edits) {
    if (edit.from >= cursor) {
      result += source.slice(cursor, edit.from) + edit.text;
      cursor = edit.to;
    }
  }
  return result + source.slice(cursor);
}

// A use case or its test, ported as it is: the relative imports lose their
// `.js` suffix (TypeScript resolves them without it).
export function portLibrary(source, from) {
  const imports = source.replace(/(\bfrom\s+['"]\.{1,2}\/[^'"]*?)\.js(['"])/g, '$1$2');
  return `// Ported from ${from} by ${SELF}\n${typeLoosely(imports)}`;
}

// ------------------------------------------------------------ Svelte screen

const LITERAL = /^(\[\]|\{\}|null|true|false|undefined|-?\d+(\.\d+)?|'[^'\\]*'|"[^"\\]*")$/;
const LABEL = /\blabel\(\s*(['"])(ui\.[^'"`$]*)\1/g;

function splitSvelte(source) {
  const script = source.match(/<script[^>]*>([\s\S]*?)<\/script>/);
  const markup = source.replace(/<script[^>]*>[\s\S]*?<\/script>/g, '').replace(/<style[^>]*>[\s\S]*?<\/style>/g, '');
  return { script: script ? script[1] : '', markup };
}

export function labelKeys(markup) {
  return [...new Set([...markup.matchAll(LABEL)].map(match => match[2]).filter(key => !key.endsWith('.')))];
}

// The comment that opens the script says what the screen is for.
function leadingComment(script) {
  const lines = [];
  for (const line of script.replace(/^\s*\n/, '').split('\n')) {
    if (!line.trim().startsWith('//')) {
      break;
    }
    lines.push(line.trim());
  }
  return lines;
}

function parseScript(script) {
  const masked = mask(script);
  const model = { props: [], states: [], derived: [], functions: [], effects: [], libs: [], components: [] };
  const covered = [];
  const inside = index => covered.some(([from, to]) => index >= from && index < to);
  const take = (from, to) => covered.push([from, to]);

  for (const match of masked.matchAll(/import\s+([\s\S]*?)\s+from\s+'([^']+)'|import\s+'([^']+)'/g)) {
    const names = match[1] ? script.slice(match.index).match(/import\s+([\s\S]*?)\s+from/)[1] : '';
    const target = script.slice(match.index).match(/from\s+'([^']+)'/)?.[1] ?? '';
    const lib = target.match(/\/lib\/([\w$-]+)\.js$/);
    if (lib) {
      const named = names.replace(/[{}]/g, '').split(',').map(name => name.trim()).filter(Boolean);
      model.libs.push({ module: lib[1], names: named });
    } else if (target.endsWith('.svelte')) {
      model.components.push(target);
    }
  }

  const props = script.match(/let\s*\{([^}]*)\}\s*=\s*\$props\(\)/);
  if (props) {
    model.props = props[1].split(',').map(entry => entry.trim()).filter(Boolean).map(entry => {
      const rest = entry.startsWith('...');
      const [name, fallback] = entry.replace(/^\.\.\./, '').split(/\s*=\s*/);
      const renamed = name.split(/\s*:\s*/);
      return { property: renamed[0], local: renamed[1] ?? renamed[0], fallback, rest, text: entry };
    });
  }

  const call = (pattern, handle) => {
    for (const match of masked.matchAll(pattern)) {
      if (inside(match.index)) {
        continue;
      }
      const open = match.index + match[0].length - 1;
      const close = closing(masked, open);
      take(match.index, close + 1);
      handle(match, script.slice(open + 1, close), open, close);
    }
  };
  call(/\blet\s+([\w$]+)\s*=\s*\$state(?:\.raw)?\(/g, (match, init) => model.states.push({ name: match[1], init: collapsed(init) }));
  call(/\blet\s+([\w$]+)\s*=\s*\$derived(?:\.by)?\(/g, (match, expression) => model.derived.push({ name: match[1], expression: collapsed(expression) }));
  call(/\b(onMount)\(/g, (match, body) => model.effects.push({ kind: 'onMount', body }));
  call(/\$effect(?:\.pre)?\(/g, (match, body) => model.effects.push({ kind: '$effect', body }));

  for (const match of masked.matchAll(/\b(async\s+)?function\s+([\w$]+)\s*\(/g)) {
    if (inside(match.index)) {
      continue;
    }
    const open = match.index + match[0].length - 1;
    const closeParameters = closing(masked, open);
    const openBody = masked.indexOf('{', closeParameters);
    const closeBody = closing(masked, openBody);
    take(match.index, closeBody + 1);
    model.functions.push({
      name: match[2],
      async: Boolean(match[1]),
      parameters: annotateParameters(script.slice(open + 1, closeParameters)),
      body: script.slice(openBody + 1, closeBody)
    });
  }
  return model;
}

// The sections of the markup, nested as they are, with the label keys each
// one uses itself (its children excluded).
function parseSections(markup) {
  const attribute = String.raw`\s+[\w:-]+(?:=(?:"[^"]*"|\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}))?`;
  const token = new RegExp(String.raw`<section((?:${attribute})*)\s*>|</section>`, 'g');
  const roots = [];
  const stack = [];
  for (const match of markup.matchAll(token)) {
    if (match[0] === '</section>') {
      const node = stack.pop();
      if (node) {
        node.end = match.index;
        node.children.forEach(child => { node.own = node.own.replace(child.text, ''); });
      }
      continue;
    }
    const node = { attributes: match[1], start: match.index + match[0].length, end: markup.length, children: [], own: '', text: '' };
    (stack.length ? stack[stack.length - 1].children : roots).push(node);
    stack.push(node);
  }
  const fill = node => {
    node.text = markup.slice(node.start, node.end);
    node.own = node.text;
    node.children.forEach(fill);
    node.children.forEach(child => { node.own = node.own.replace(child.text, ''); });
  };
  roots.forEach(fill);
  return roots;
}

function jsxAttributes(raw) {
  const result = [];
  for (const match of raw.matchAll(/([\w:-]+)=(?:"([^"]*)"|\{((?:[^{}]|\{[^{}]*\})*)\})/g)) {
    const [, name, literal, expression] = match;
    const target = { class: 'className', id: 'id', 'aria-label': 'aria-label', 'aria-labelledby': 'aria-labelledby' }[name];
    if (!target) {
      continue;
    }
    if (literal !== undefined) {
      result.push(`${target}="${literal}"`);
    } else if (/^label\(\s*(['"])[^'"`$]*\1\s*\)$/.test(expression.trim())) {
      result.push(`${target}={${expression.trim()}}`);
    } else {
      result.push(`${target}={undefined /* TODO port: ${collapsed(expression)} */}`);
    }
  }
  return result;
}

function renderSection(node, indent) {
  const attributes = jsxAttributes(node.attributes);
  const keys = labelKeys(node.own);
  const opening = `<section${attributes.map(attribute => ` ${attribute}`).join('')}>`;
  const inner = [];
  const note = `TODO port: markup of this section (blocks, loops, components)${keys.length ? `, label keys: ${keys.join(', ')}` : ''}`;
  inner.push(`${indent}  {/* ${note} */}`);
  node.children.forEach(child => inner.push(renderSection(child, `${indent}  `)));
  return `${indent}${opening}\n${inner.join('\n')}\n${indent}</section>`;
}

const pascal = name => name.replace(/(^|[-_ ])(\w)/g, (all, separator, letter) => letter.toUpperCase());

function paramsText(properties) {
  return properties.map(property => `  ${property}: any;`).join('\n');
}

const sample = (parameters) => parameters.map(({ property }) => `      ${property}: ${property === 'label'
  ? '(key: string) => key' : 'undefined'},`).join('\n');

export function convertScreen(source, name) {
  const { script, markup } = splitSvelte(source);
  const model = parseScript(script);
  const header = leadingComment(script);
  const headerText = header.length ? `${header.join('\n')}\n` : `// ${name}: ported from Svelte by ${SELF}\n`;
  const keys = labelKeys(markup);
  const folder = kebab(name);
  const parameters = model.props.filter(property => !property.rest);
  const hook = `use${name}ViewModel`;

  const react = ['useState'];
  if (model.derived.length) {
    react.push('useMemo');
  }
  if (model.functions.length) {
    react.push('useCallback');
  }
  if (model.effects.length) {
    react.push('useEffect');
  }
  const body = [];
  for (const state of model.states) {
    const setter = `set${state.name[0].toUpperCase()}${state.name.slice(1)}`;
    if (LITERAL.test(state.init)) {
      body.push(`  const [${state.name}, ${setter}] = useState<any>(${state.init});`);
    } else {
      body.push(`  // TODO port: initial value ${state.init}`);
      body.push(`  const [${state.name}, ${setter}] = useState<any>(undefined);`);
    }
  }
  for (const derived of model.derived) {
    body.push(`  // TODO port: ${derived.expression}`);
    body.push(`  const ${derived.name} = useMemo<any>(() => undefined, []); // TODO port: dependencies`);
  }
  for (const fn of model.functions) {
    body.push(`  const ${fn.name} = useCallback(${fn.async ? 'async ' : ''}(${fn.parameters}) => {`);
    body.push('    // TODO port: rewrite with the setters and the use cases; original body:');
    body.push(asComment(fn.body, '    '));
    body.push('  }, []); // TODO port: dependencies');
  }
  for (const effect of model.effects) {
    body.push(`  useEffect(() => {`);
    body.push(`    // TODO port (from ${effect.kind}): original:`);
    body.push(asComment(effect.body, '    '));
    body.push(`  }, []); // TODO port: dependencies`);
  }
  const returned = [
    ...model.states.flatMap(state => [state.name, `set${state.name[0].toUpperCase()}${state.name.slice(1)}`]),
    ...model.derived.map(derived => derived.name),
    ...model.functions.map(fn => fn.name)
  ];
  // Unused names are an error under noUnusedLocals: list them until ported.
  const lines = [...model.props.filter(property => !property.rest).map(property => property.local),
    ...model.libs.flatMap(lib => lib.names)];
  const importLines = model.libs.map(lib => `import { ${lib.names.join(', ')} } from '../../usecases/${lib.module}';`);
  const destructure = model.props.map(property => property.text.replace(/^(\w+)\s*:\s*(\w+)/, '$1: $2')).join(', ');

  const viewModel = [
    headerText.trimEnd(),
    '',
    `import { ${react.join(', ')} } from 'react';`,
    ...importLines,
    '',
    parameters.length
      ? `export interface ${name}Params {\n${paramsText(parameters.map(property => property.property))}\n}`
      : `export type ${name}Params = Record<string, never>;`,
    '',
    `export function ${hook}(${parameters.length ? `{ ${destructure} }: ${name}Params` : `_params: ${name}Params = {}`}) {`,
    ...(lines.length ? [`  void [${lines.join(', ')}]; // TODO port: call the use cases, then remove this line`] : []),
    ...body,
    `  return { ${returned.join(', ')} };`,
    '}',
    '',
    `export type ${name}ViewModel = ReturnType<typeof ${hook}>;`,
    ''
  ].join('\n');

  const sections = parseSections(markup);
  const jsx = sections.length
    ? sections.map(section => renderSection(section, '    ')).join('\n')
    : `    <div>\n      {/* TODO port: markup */}\n    </div>`;
  const usesLabel = /\blabel\(/.test(jsx) && parameters.some(property => property.property === 'label');
  const view = [
    headerText.trimEnd(),
    '',
    ...(keys.length ? ['// Label keys used by the markup:', ...keys.map(key => `//   ${key}`), ''] : []),
    ...(model.libs.length ? [`// Use cases to port first (--lib): ${model.libs.map(lib => lib.module).join(', ')}`] : []),
    ...(model.components.length ? [`// Components to port: ${model.components.join(', ')}`, ''] : []),
    `import type { ${name}Params, ${name}ViewModel } from './${hook}';`,
    '',
    `export type ${name}ViewProps = ${name}Params & ${name}ViewModel;`,
    '',
    `export function ${name}View(${usesLabel ? 'props' : '_props'}: ${name}ViewProps) {`,
    ...(usesLabel ? ['  const { label } = props;'] : []),
    '  return (',
    jsx,
    '  );',
    '}',
    ''
  ].join('\n');

  const sampleParams = parameters.length
    ? `    const params: ${name}Params = {\n${sample(parameters)}\n    };`
    : '    const params: Record<string, never> = {};';
  const initial = model.states.filter(state => LITERAL.test(state.init))
    .map(state => `    expect(result.current.${state.name}).toEqual(${state.init});`);
  const viewTest = [
    `import { render, renderHook } from '@testing-library/react';`,
    `import { describe, expect, it } from 'vitest';`,
    `import { ${name}View } from './${name}View';`,
    `import { ${hook}${parameters.length ? `, type ${name}Params` : ''} } from './${hook}';`,
    '',
    `describe('${name}View', () => {`,
    `  it('renders the initial state of its view model', () => {`,
    sampleParams,
    `    const { result } = renderHook(() => ${hook}(params));`,
    `    const { container } = render(<${name}View {...params} {...result.current} />);`,
    '    expect(container.firstChild).not.toBeNull();',
    '  });',
    '});',
    ''
  ].join('\n');
  const viewModelTest = [
    `import { renderHook } from '@testing-library/react';`,
    `import { describe, expect, it } from 'vitest';`,
    `import { ${hook}${parameters.length ? `, type ${name}Params` : ''} } from './${hook}';`,
    '',
    `describe('${hook}', () => {`,
    `  it('starts with the initial state of the screen', () => {`,
    sampleParams,
    `    const { result } = renderHook(() => ${hook}(params));`,
    ...(initial.length ? initial : ['    expect(result.current).toBeDefined();']),
    '  });',
    '});',
    ''
  ].join('\n');

  return {
    files: {
      [`screens/${folder}/${name}View.tsx`]: view,
      [`screens/${folder}/${hook}.ts`]: viewModel,
      [`screens/${folder}/${name}View.test.tsx`]: viewTest,
      [`screens/${folder}/${hook}.test.ts`]: viewModelTest
    },
    modules: model.libs.map(lib => lib.module),
    components: model.components
  };
}

// --------------------------------------------------------------------- CLI

function write(files, out, { dryRun, force }) {
  const targets = Object.keys(files).map(path => join(out, path));
  const existing = targets.filter(target => existsSync(target));
  if (existing.length && !force) {
    console.error(`refusing to overwrite (use --force):\n${existing.map(target => `  ${target}`).join('\n')}`);
    return 1;
  }
  for (const [path, content] of Object.entries(files)) {
    const target = join(out, path);
    console.log(`${dryRun ? 'would write' : 'wrote'} ${target}`);
    if (!dryRun) {
      mkdirSync(dirname(target), { recursive: true });
      writeFileSync(target, content);
    }
  }
  return 0;
}

export function run(argv) {
  const options = { out: 'webui/src', src: join(root, DEFAULT_SRC), dryRun: false, force: false, lib: null, screen: null };
  for (let index = 0; index < argv.length; index++) {
    const argument = argv[index];
    if (argument === '--out') {
      options.out = argv[++index];
    } else if (argument === '--src') {
      options.src = resolve(argv[++index]);
    } else if (argument === '--lib') {
      options.lib = argv[++index];
    } else if (argument === '--dry-run') {
      options.dryRun = true;
    } else if (argument === '--force') {
      options.force = true;
    } else {
      options.screen = argument;
    }
  }
  const out = resolve(options.out);
  if (options.lib) {
    const files = {};
    const module = options.lib;
    const base = join(options.src, 'lib', module);
    if (!existsSync(`${base}.js`)) {
      console.error(`no such use case: ${base}.js`);
      return 1;
    }
    const from = `${DEFAULT_SRC}/lib/${module}`;
    files[`usecases/${module}.ts`] = portLibrary(readFileSync(`${base}.js`, 'utf8'), `${from}.js`);
    if (existsSync(`${base}.test.js`)) {
      files[`usecases/${module}.test.ts`] = portLibrary(readFileSync(`${base}.test.js`, 'utf8'), `${from}.test.js`);
    } else {
      console.error(`warning: no test ${base}.test.js, only the use case is ported`);
    }
    return write(files, out, options);
  }
  if (!options.screen) {
    console.error('usage: svelte2react.mjs <Screen.svelte> | --lib <module> [--out webui/src] [--dry-run] [--force]');
    return 2;
  }
  const name = pascal(basename(options.screen, '.svelte'));
  const converted = convertScreen(readFileSync(options.screen, 'utf8'), name);
  const status = write(converted.files, out, options);
  if (status === 0 && converted.modules.length) {
    console.log(`use cases to port: ${converted.modules.map(module => `--lib ${module}`).join(', ')}`);
  }
  if (status === 0 && converted.components.length) {
    console.log(`components to port: ${converted.components.join(', ')}`);
  }
  return status;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  process.exitCode = run(process.argv.slice(2));
}
