// Svelte 5 markup -> JSX, deterministically (a tokenizer and bracket matching,
// no AI). Used by svelte2react.mjs for the View of a screen.
//
// What converts: attributes (class, for, events, bind:value/checked,
// class:x, style:x), {#if}, {#each}, {@html}, {label(...)}, void elements,
// child components. What stays a `{/* TODO port: ... */}` comment (never
// dropped): {#await}, {#key}, {#snippet}, {@const}, {@render}, <svelte:...>,
// use:/transition:/bind:this and event modifiers.
//
// The output parses as TSX; it does not typecheck against the real ViewModel.

const VOID = new Set(['area', 'base', 'br', 'col', 'embed', 'hr', 'img', 'input', 'link', 'meta', 'param', 'source', 'track', 'wbr']);

const ATTRIBUTES = {
  class: 'className', for: 'htmlFor', tabindex: 'tabIndex', readonly: 'readOnly', maxlength: 'maxLength',
  minlength: 'minLength', colspan: 'colSpan', rowspan: 'rowSpan', autocomplete: 'autoComplete',
  autofocus: 'autoFocus', enctype: 'encType', novalidate: 'noValidate', datetime: 'dateTime',
  contenteditable: 'contentEditable', crossorigin: 'crossOrigin', srcset: 'srcSet', accesskey: 'accessKey',
  'accept-charset': 'acceptCharset', 'http-equiv': 'httpEquiv', cellpadding: 'cellPadding',
  cellspacing: 'cellSpacing', usemap: 'useMap', formaction: 'formAction', allowfullscreen: 'allowFullScreen',
  playsinline: 'playsInline', spellcheck: 'spellCheck', inputmode: 'inputMode', enterkeyhint: 'enterKeyHint',
  hreflang: 'hrefLang', srclang: 'srcLang', 'xlink:href': 'xlinkHref',
  ...Object.fromEntries(['stroke-width', 'stroke-linecap', 'stroke-linejoin', 'stroke-dasharray', 'stroke-dashoffset',
    'stroke-opacity', 'fill-opacity', 'fill-rule', 'clip-rule', 'clip-path', 'font-size', 'font-family',
    'text-anchor', 'stop-color', 'stop-opacity', 'marker-end', 'marker-start', 'marker-mid', 'dominant-baseline',
    'vector-effect'].map(name => [name, name.replace(/-(\w)/g, (_all, letter) => letter.toUpperCase())]))
};

const EVENTS = {
  click: 'Click', dblclick: 'DoubleClick', change: 'Change', input: 'Input', submit: 'Submit', reset: 'Reset',
  keydown: 'KeyDown', keyup: 'KeyUp', keypress: 'KeyPress', focus: 'Focus', blur: 'Blur',
  mouseenter: 'MouseEnter', mouseleave: 'MouseLeave', mouseover: 'MouseOver', mouseout: 'MouseOut',
  mousedown: 'MouseDown', mouseup: 'MouseUp', mousemove: 'MouseMove', pointerdown: 'PointerDown',
  pointerup: 'PointerUp', pointermove: 'PointerMove', pointerenter: 'PointerEnter', pointerleave: 'PointerLeave',
  dragstart: 'DragStart', dragend: 'DragEnd', dragover: 'DragOver', dragenter: 'DragEnter',
  dragleave: 'DragLeave', drop: 'Drop', scroll: 'Scroll', wheel: 'Wheel', touchstart: 'TouchStart',
  touchend: 'TouchEnd', touchmove: 'TouchMove', contextmenu: 'ContextMenu', paste: 'Paste', copy: 'Copy',
  cut: 'Cut', load: 'Load', error: 'Error', select: 'Select', toggle: 'Toggle', invalid: 'Invalid'
};

const NUMERIC = new Set(['tabIndex', 'colSpan', 'rowSpan', 'maxLength', 'minLength', 'size', 'rows', 'cols', 'width', 'height']);

const KEYWORDS = new Set(['true', 'false', 'null', 'undefined', 'this', 'typeof', 'instanceof', 'in', 'of', 'new',
  'void', 'delete', 'async', 'await', 'function', 'return', 'if', 'else', 'NaN', 'Infinity', 'let', 'const', 'var']);

const comment = text => `{/* ${sanitize(text)} */}`;
const sanitize = text => text.replace(/\*\//g, '* /').replace(/\s+/g, ' ').trim();
const attributeComment = text => `/* ${sanitize(text)} */`;
const capital = name => `${name[0].toUpperCase()}${name.slice(1)}`;

// ---------------------------------------------------------------- scanning

function skipString(source, index) {
  const quote = source[index];
  let end = index + 1;
  while (end < source.length && source[end] !== quote) {
    end += source[end] === '\\' ? 2 : 1;
  }
  return end;
}

function skipTemplate(source, index) {
  let end = index + 1;
  while (end < source.length && source[end] !== '`') {
    if (source[end] === '\\') {
      end += 2;
    } else if (source[end] === '$' && source[end + 1] === '{') {
      const close = scanExpression(source, end + 1);
      end = close < 0 ? source.length : close + 1;
    } else {
      end++;
    }
  }
  return end;
}

// Index of the `}` closing the `{` at `start`, or -1.
export function scanExpression(source, start) {
  let depth = 0;
  for (let index = start; index < source.length; index++) {
    const character = source[index];
    if (character === "'" || character === '"') {
      index = skipString(source, index);
    } else if (character === '`') {
      index = skipTemplate(source, index);
    } else if (character === '/' && source[index + 1] === '/') {
      const end = source.indexOf('\n', index);
      index = end < 0 ? source.length : end;
    } else if (character === '/' && source[index + 1] === '*') {
      const end = source.indexOf('*/', index + 2);
      index = end < 0 ? source.length : end + 1;
    } else if (character === '{') {
      depth++;
    } else if (character === '}' && --depth === 0) {
      return index;
    }
  }
  return -1;
}

// Positions of `text` that are outside any bracket or string.
function topLevel(text, visit) {
  let depth = 0;
  for (let index = 0; index < text.length; index++) {
    const character = text[index];
    if (character === "'" || character === '"') {
      index = skipString(text, index);
    } else if (character === '`') {
      index = skipTemplate(text, index);
    } else if ('([{'.includes(character)) {
      depth++;
    } else if (')]}'.includes(character)) {
      depth--;
    } else if (depth === 0 && visit(index) === true) {
      return index;
    }
  }
  return -1;
}

function splitCommas(text) {
  const parts = [];
  let from = 0;
  topLevel(text, index => {
    if (text[index] === ',') {
      parts.push(text.slice(from, index));
      from = index + 1;
    }
    return false;
  });
  parts.push(text.slice(from));
  return parts.map(part => part.trim());
}

const identifiers = text => [...text.matchAll(/[A-Za-z_$][\w$]*/g)].map(match => match[0]);

// ----------------------------------------------------------------- parsing

export function parseMarkup(source) {
  let pos = 0;
  const sticky = pattern => {
    const regex = new RegExp(pattern.source, 'y');
    return at => {
      regex.lastIndex = at;
      return regex.exec(source);
    };
  };
  const tagName = sticky(/<([A-Za-z][\w:.-]*)/);
  const closeTag = sticky(/<\/\s*([\w:.-]+)\s*>/);
  const attributeName = sticky(/[^\s=/>{]+/);
  const spaces = () => {
    while (pos < source.length && /\s/.test(source[pos])) {
      pos++;
    }
  };

  function parseAttributeValue() {
    const quote = source[pos];
    if (quote === '{') {
      const end = scanExpression(source, pos);
      const code = source.slice(pos + 1, end < 0 ? source.length : end);
      pos = end < 0 ? source.length : end + 1;
      return { parts: [{ expr: code }], braced: true };
    }
    if (quote === '"' || quote === "'") {
      pos++;
      const parts = [];
      let text = '';
      while (pos < source.length && source[pos] !== quote) {
        if (source[pos] === '{') {
          const end = scanExpression(source, pos);
          if (end >= 0) {
            if (text) {
              parts.push({ text });
              text = '';
            }
            parts.push({ expr: source.slice(pos + 1, end) });
            pos = end + 1;
            continue;
          }
        }
        text += source[pos++];
      }
      if (text || parts.length === 0) {
        parts.push({ text });
      }
      pos++;
      return { parts, braced: false };
    }
    const start = pos;
    while (pos < source.length && !/[\s>]/.test(source[pos])) {
      pos++;
    }
    return { parts: [{ text: source.slice(start, pos) }], braced: false };
  }

  function parseElement() {
    const opening = tagName(pos);
    const name = opening[1];
    pos += opening[0].length;
    const attributes = [];
    let selfClosing = false;
    for (;;) {
      spaces();
      if (pos >= source.length) {
        break;
      }
      if (source[pos] === '/' && source[pos + 1] === '>') {
        selfClosing = true;
        pos += 2;
        break;
      }
      if (source[pos] === '>') {
        pos++;
        break;
      }
      if (source[pos] === '{') {
        const end = scanExpression(source, pos);
        if (end < 0) {
          pos++;
          continue;
        }
        const body = source.slice(pos + 1, end).trim();
        if (body.startsWith('...')) {
          attributes.push({ spread: body.slice(3).trim() });
        } else if (body.startsWith('@')) {
          attributes.push({ name: `@${body.slice(1).trim()}`, parts: [], none: true });
        } else {
          attributes.push({ name: body, parts: [{ expr: body }], braced: true });
        }
        pos = end + 1;
        continue;
      }
      const found = attributeName(pos);
      if (!found) {
        pos++;
        continue;
      }
      pos += found[0].length;
      let probe = pos;
      while (probe < source.length && /\s/.test(source[probe])) {
        probe++;
      }
      if (source[probe] === '=') {
        pos = probe + 1;
        spaces();
        attributes.push({ name: found[0], ...parseAttributeValue() });
      } else {
        attributes.push({ name: found[0], parts: [], none: true });
      }
    }
    const node = { type: 'element', name, attributes, children: [], selfClosing };
    if (selfClosing || VOID.has(name)) {
      return node;
    }
    const { nodes, term } = parseChildren();
    node.children = nodes;
    if (term && term.type === 'close' && term.name.toLowerCase() === name.toLowerCase()) {
      pos = term.to;
    }
    return node;
  }

  // Reads children up to a closing tag, a `{:...}` or a `{/...}`; the
  // terminator is returned, not consumed.
  function parseChildren() {
    const nodes = [];
    let text = '';
    const flush = () => {
      if (text) {
        nodes.push({ type: 'text', value: text });
        text = '';
      }
    };
    while (pos < source.length) {
      const character = source[pos];
      if (character === '<' && source.startsWith('<!--', pos)) {
        const end = source.indexOf('-->', pos + 4);
        flush();
        nodes.push({ type: 'comment', value: source.slice(pos + 4, end < 0 ? source.length : end) });
        pos = end < 0 ? source.length : end + 3;
      } else if (character === '<' && source[pos + 1] === '/') {
        const found = closeTag(pos);
        if (found) {
          flush();
          return { nodes, term: { type: 'close', name: found[1], from: pos, to: pos + found[0].length } };
        }
        text += character;
        pos++;
      } else if (character === '<' && /[A-Za-z]/.test(source[pos + 1] ?? '')) {
        flush();
        nodes.push(parseElement());
      } else if (character === '{') {
        const end = scanExpression(source, pos);
        if (end < 0) {
          text += character;
          pos++;
          continue;
        }
        const body = source.slice(pos + 1, end);
        flush();
        if (body[0] === ':') {
          return { nodes, term: { type: 'cont', body: body.slice(1).trim(), from: pos, to: end + 1 } };
        }
        if (body[0] === '/') {
          return { nodes, term: { type: 'end', kind: body.slice(1).trim(), from: pos, to: end + 1 } };
        }
        pos = end + 1;
        if (body[0] === '#') {
          nodes.push(parseBlock(body.slice(1).trim()));
        } else if (body[0] === '@') {
          const [, kind, rest] = /^@(\w+)\s*([\s\S]*)$/.exec(body) ?? [];
          nodes.push({ type: kind === 'html' ? 'html' : 'tag', kind, code: rest ?? body });
        } else {
          nodes.push({ type: 'expr', code: body });
        }
      } else {
        text += character;
        pos++;
      }
    }
    flush();
    return { nodes, term: null };
  }

  function endOf(term, kind) {
    if (term && term.type === 'end' && term.kind.startsWith(kind)) {
      pos = term.to;
    }
  }

  function parseBlock(head) {
    const [, kind, rest] = /^(\w+)\s*([\s\S]*)$/.exec(head) ?? [, 'unknown', head];
    if (kind === 'if') {
      const node = { type: 'if', branches: [], otherwise: null };
      let test = rest;
      let inElse = false;
      for (;;) {
        const { nodes, term } = parseChildren();
        if (inElse) {
          node.otherwise = nodes;
        } else {
          node.branches.push({ test, children: nodes });
        }
        if (term && term.type === 'cont' && /^else\b/.test(term.body)) {
          pos = term.to;
          const chained = /^else\s+if\s+([\s\S]*)$/.exec(term.body);
          if (chained) {
            test = chained[1];
          } else {
            inElse = true;
          }
          continue;
        }
        endOf(term, 'if');
        return node;
      }
    }
    if (kind === 'each') {
      const node = { type: 'each', ...parseEachHead(rest), children: [], otherwise: null };
      const first = parseChildren();
      node.children = first.nodes;
      if (first.term && first.term.type === 'cont' && /^else\b/.test(first.term.body)) {
        pos = first.term.to;
        const second = parseChildren();
        node.otherwise = second.nodes;
        endOf(second.term, 'each');
      } else {
        endOf(first.term, 'each');
      }
      return node;
    }
    if (kind === 'await') {
      const inline = /^([\s\S]*?)\s+then(?:\s+([\s\S]*))?$/.exec(rest);
      const node = { type: 'await', expr: inline ? inline[1] : rest, pending: [], thenVar: inline?.[2]?.trim() ?? '', then: null, catchVar: '', catch: null };
      let target = inline ? 'then' : 'pending';
      for (;;) {
        const { nodes, term } = parseChildren();
        if (target === 'pending') {
          node.pending = nodes;
        } else {
          node[target] = nodes;
        }
        const next = term && term.type === 'cont' ? /^(then|catch)\b\s*([\s\S]*)$/.exec(term.body) : null;
        if (next) {
          pos = term.to;
          target = next[1];
          node[`${target}Var`] = next[2].trim();
          continue;
        }
        endOf(term, 'await');
        return node;
      }
    }
    const { nodes, term } = parseChildren();
    endOf(term, kind);
    return { type: kind === 'key' ? 'key' : kind === 'snippet' ? 'snippet' : 'unknown', head: rest, block: kind, children: nodes };
  }

  const nodes = [];
  for (;;) {
    const found = parseChildren();
    nodes.push(...found.nodes);
    if (!found.term) {
      return nodes;
    }
    nodes.push({ type: 'tag', kind: 'stray', code: source.slice(found.term.from, found.term.to) });
    pos = found.term.to;
  }
}

function parseEachHead(rest) {
  const split = topLevel(rest, index => {
    const probe = /^\s+as\s+/.exec(rest.slice(index));
    return /\s/.test(rest[index]) && probe !== null;
  });
  if (split < 0) {
    return { list: rest.trim(), pattern: '_item', index: '', key: '' };
  }
  const list = rest.slice(0, split).trim();
  let after = rest.slice(split).replace(/^\s+as\s+/, '').trim();
  let key = '';
  if (after.endsWith(')')) {
    let depth = 0;
    for (let index = after.length - 1; index >= 0; index--) {
      depth += after[index] === ')' ? 1 : after[index] === '(' ? -1 : 0;
      if (depth === 0) {
        if (index > 0 && /\s/.test(after[index - 1])) {
          key = after.slice(index + 1, -1).trim();
          after = after.slice(0, index).trim();
        }
        break;
      }
    }
  }
  const [pattern, index = ''] = splitCommas(after);
  return { list, pattern, index, key };
}

// -------------------------------------------------------------- expressions

function arrowParameters(code) {
  const names = new Set();
  for (const match of code.matchAll(/\(([^()]*)\)\s*=>/g)) {
    identifiers(match[1]).forEach(name => names.add(name));
  }
  for (const match of code.matchAll(/([A-Za-z_$][\w$]*)\s*=>/g)) {
    names.add(match[1]);
  }
  return names;
}

function assignmentEnd(code, from) {
  let depth = 0;
  for (let index = from; index < code.length; index++) {
    const character = code[index];
    if (character === "'" || character === '"') {
      index = skipString(code, index);
    } else if (character === '`') {
      index = skipTemplate(code, index);
    } else if ('([{'.includes(character)) {
      depth++;
    } else if (')]}'.includes(character)) {
      if (--depth < 0) {
        return index;
      }
    } else if (depth === 0 && (character === ';' || character === ',')) {
      return index;
    }
  }
  return code.length;
}

// A script name becomes `vm.<name>`; `x = v` on a state becomes `vm.setX(v)`.
// Local names (each variables, arrow parameters, {@const}) stay as they are.
export function rewriteExpression(code, context, scope) {
  return rewrite(code, context, new Set([...scope, ...arrowParameters(code)]));
}

function rewrite(code, context, locals) {
  let out = '';
  let index = 0;
  let previous = '';
  const stack = [];
  const isObject = () => stack[stack.length - 1] === 'obj';
  while (index < code.length) {
    const character = code[index];
    if (character === "'" || character === '"') {
      const end = skipString(code, index);
      out += code.slice(index, end + 1);
      index = end + 1;
      previous = character;
    } else if (character === '`') {
      out += '`';
      index++;
      while (index < code.length && code[index] !== '`') {
        if (code[index] === '\\') {
          out += code.slice(index, index + 2);
          index += 2;
        } else if (code[index] === '$' && code[index + 1] === '{') {
          const end = scanExpression(code, index + 1);
          if (end < 0) {
            out += code.slice(index);
            index = code.length;
          } else {
            out += `\${${rewrite(code.slice(index + 2, end), context, locals)}}`;
            index = end + 1;
          }
        } else {
          out += code[index++];
        }
      }
      out += '`';
      index++;
      previous = '`';
    } else if (/\s/.test(character)) {
      out += character;
      index++;
    } else if ('([{'.includes(character)) {
      stack.push(character === '{' ? (previous === '' || '(,=:[?{'.includes(previous) ? 'obj' : 'blk') : character);
      out += character;
      index++;
      previous = character;
    } else if (')]}'.includes(character)) {
      stack.pop();
      out += character;
      index++;
      previous = character;
    } else if (/\d/.test(character)) {
      const number = /^[\w.]*/.exec(code.slice(index))[0];
      out += number;
      index += number.length;
      previous = '0';
    } else if (/[A-Za-z_$]/.test(character)) {
      const name = /^[A-Za-z_$][\w$]*/.exec(code.slice(index))[0];
      index += name.length;
      const before = out.trimEnd();
      const rest = code.slice(index);
      const next = /^\s*(.)/.exec(rest)?.[1] ?? '';
      const key = isObject() && (previous === '{' || previous === ',');
      const property = before.endsWith('.') && !before.endsWith('...');
      const known = context.names.has(name) && !locals.has(name) && !KEYWORDS.has(name);
      previous = 'a';
      if (property || (key && next === ':') || !known) {
        out += name;
      } else if (key && (next === '}' || next === ',')) {
        out += `${name}: vm.${name}`;
      } else if (context.states.has(name) && /^\s*(?:\+\+|--)/.test(rest)) {
        const step = /^\s*(\+\+|--)/.exec(rest)[1];
        out += `vm.set${capital(name)}(vm.${name} ${step === '++' ? '+' : '-'} 1)`;
        index += /^\s*(?:\+\+|--)/.exec(rest)[0].length;
      } else if (context.states.has(name) && /^\s*(?:(?:[-+*/%]|\|\||&&|\?\?)=|=(?![=>]))/.test(rest)) {
        const operator = /^\s*((?:[-+*/%]|\|\||&&|\?\?)?)=/.exec(rest);
        const from = index + operator[0].length;
        const end = assignmentEnd(code, from);
        const value = rewrite(code.slice(from, end).trim(), context, locals);
        out += operator[1] ? `vm.set${capital(name)}(vm.${name} ${operator[1]} ${value})` : `vm.set${capital(name)}(${value})`;
        index = end;
        previous = ')';
      } else {
        out += `vm.${name}`;
      }
    } else {
      out += character;
      index++;
      previous = character;
    }
  }
  return out;
}

// ---------------------------------------------------------------- rendering

const templateText = text => text.replace(/\\/g, '\\\\').replace(/`/g, '\\`').replace(/\$\{/g, '\\${');

// The value of an attribute, as one JavaScript expression.
function valueExpression(attribute, context, scope) {
  const parts = attribute.parts;
  if (parts.length === 1 && parts[0].expr !== undefined) {
    return rewriteExpression(parts[0].expr.trim(), context, scope);
  }
  if (parts.every(part => part.text !== undefined)) {
    return JSON.stringify(parts.map(part => part.text).join(''));
  }
  return `\`${parts.map(part => (part.text !== undefined ? templateText(part.text)
    : `\${${rewriteExpression(part.expr.trim(), context, scope)}}`)).join('')}\``;
}

const textOnly = attribute => attribute.parts.length > 0 && attribute.parts.every(part => part.text !== undefined);

function simpleAttribute(name, attribute, context, scope) {
  if (attribute.none) {
    return name;
  }
  if (textOnly(attribute)) {
    const text = attribute.parts.map(part => part.text).join('');
    if (NUMERIC.has(name) && /^-?\d+$/.test(text)) {
      return `${name}={${text}}`;
    }
    return /["\n]/.test(text) ? `${name}={${JSON.stringify(text)}}` : `${name}="${text}"`;
  }
  return `${name}={${valueExpression(attribute, context, scope)}}`;
}

function styleEntries(text) {
  return text.split(';').map(declaration => declaration.trim()).filter(Boolean).map(declaration => {
    const colon = declaration.indexOf(':');
    return { property: declaration.slice(0, colon).trim(), value: JSON.stringify(declaration.slice(colon + 1).trim()) };
  });
}

const styleKey = property => (property.startsWith('--') ? `'${property}'` : property.replace(/^-ms-/, 'ms-').replace(/-(\w)/g, (_all, letter) => letter.toUpperCase()));

function renderAttributes(node, context, scope) {
  const component = /^[A-Z]/.test(node.name) || node.name.includes('.');
  const entries = [];
  const slot = { className: null, style: null, onChange: null };
  const classDirectives = [];
  const styleItems = [];
  let classBase = null;
  const bindChange = [];
  const events = {};
  const place = key => {
    if (!slot[key]) {
      slot[key] = { slot: key };
      entries.push(slot[key]);
    }
  };

  for (const attribute of node.attributes) {
    if (attribute.spread !== undefined) {
      entries.push(`{...${rewriteExpression(attribute.spread, context, scope)}}`);
      continue;
    }
    const raw = attribute.name;
    const [name, ...modifiers] = raw.split('|');
    const original = attribute.none ? raw : `${raw}=${attribute.parts.map(part => part.text ?? `{${part.expr}}`).join('')}`;
    const todo = reason => entries.push(attributeComment(`TODO port: ${reason}${original}`));
    if (raw.startsWith('@')) {
      todo('');
    } else if (/^(use|transition|in|out|animate|let):/.test(raw) || raw === 'bind:this' || /^bind:(group|files|open|innerHTML|textContent)/.test(raw)) {
      todo('');
    } else if (raw.startsWith('bind:')) {
      const property = name.slice(5);
      const target = attribute.parts[0]?.expr?.trim() ?? property;
      if (component) {
        entries.push(`${property}={${rewriteExpression(target, context, scope)}}`);
        todo('two-way binding, pass a setter: ');
      } else if (/^[\w$]+$/.test(target) && context.states.has(target) && !scope.has(target) && (property === 'value' || property === 'checked')) {
        entries.push(`${property}={vm.${target}}`);
        bindChange.push(`vm.set${capital(target)}(event.target.${property})`);
        place('onChange');
      } else {
        entries.push(`${property}={${rewriteExpression(target, context, scope)}}`);
        todo('bind to a state setter: ');
      }
    } else if (raw.startsWith('class:') && !component) {
      const cls = name.slice(6);
      const condition = attribute.parts[0]?.expr?.trim() ?? cls;
      classDirectives.push({ cls, condition: rewriteExpression(condition, context, scope) });
      place('className');
    } else if (raw.startsWith('style:') && !component) {
      const property = name.slice(6);
      const value = attribute.none ? rewriteExpression(property, context, scope) : valueExpression(attribute, context, scope);
      styleItems.push(`${styleKey(property)}: ${value}`);
      place('style');
      if (modifiers.length) {
        todo('style modifier: ');
      }
    } else if (raw === 'class') {
      classBase = attribute;
      place('className');
    } else if (raw === 'style' && !component) {
      if (textOnly(attribute)) {
        styleItems.unshift(...styleEntries(attribute.parts.map(part => part.text).join(''))
          .map(entry => `${styleKey(entry.property)}: ${entry.value}`));
      } else {
        todo('dynamic style attribute: ');
      }
      place('style');
    } else if (/^on:?[a-z]+$/.test(name) && !component) {
      const event = name.replace(/^on:?/, '');
      const reactName = `on${EVENTS[event] ?? capital(event)}`;
      const handler = attribute.none ? null : valueExpression(attribute, context, scope);
      if (modifiers.length) {
        todo(`event modifier |${modifiers.join('|')}: `);
      }
      if (handler === null) {
        todo('event forwarding: ');
      } else if (reactName === 'onChange') {
        events.onChange = handler;
        place('onChange');
      } else {
        entries.push(`${reactName}={${handler}}`);
      }
    } else if (name.startsWith('on:') && component) {
      todo('component event, make it a callback prop: ');
    } else if (name.includes(':') && !ATTRIBUTES[name]) {
      todo('namespaced attribute: ');
    } else {
      const target = component ? (name === 'class' ? 'className' : name) : (ATTRIBUTES[name] ?? name);
      entries.push(simpleAttribute(target, attribute, context, scope));
    }
  }

  const render = [];
  for (const entry of entries) {
    if (typeof entry === 'string') {
      render.push(entry);
    } else if (entry.slot === 'className') {
      render.push(classAttribute(classBase, classDirectives, context, scope));
    } else if (entry.slot === 'style') {
      render.push(`style={{ ${styleItems.join(', ')} }}`);
    } else if (entry.slot === 'onChange') {
      const chain = [...bindChange];
      if (events.onChange) {
        render.push(chain.length ? `onChange={event => { ${chain.join('; ')}; (${events.onChange})(event); }}` : `onChange={${events.onChange}}`);
      } else {
        render.push(`onChange={event => ${chain.length > 1 ? `{ ${chain.join('; ')}; }` : chain[0]}}`);
      }
    }
  }
  return render;
}

function classAttribute(base, directives, context, scope) {
  if (!directives.length) {
    return simpleAttribute('className', base, context, scope);
  }
  let text = '';
  if (base) {
    for (const part of base.parts) {
      text += part.text !== undefined ? templateText(part.text) : `\${${rewriteExpression(part.expr.trim(), context, scope)}}`;
    }
  }
  const added = directives.map(({ cls, condition }) => `\${${condition} ? ' ${cls}' : ''}`).join('');
  return base ? `className={\`${text}${added}\`}` : `className={\`${added}\`.trim()}`;
}

function escapeText(text) {
  return text.replace(/[{}<>]/g, character => `{'${character}'}`);
}

// Names declared by a pattern or a head, for the scope of a block.
const declared = text => identifiers(text).filter(name => !KEYWORDS.has(name));

function withScope(scope, names) {
  return new Set([...scope, ...names]);
}

function constNames(nodes) {
  return nodes.filter(node => node.type === 'tag' && node.kind === 'const')
    .flatMap(node => declared(node.code.split('=')[0]));
}

const meaningful = nodes => nodes.filter(node => !(node.type === 'text' && !node.value.trim())
  && !(node.type === 'comment' && /^\s*svelte-ignore/.test(node.value)));

// A branch of a ternary or the body of a map: one element, else a fragment.
function renderBranch(nodes, context, outer, indent, key = null) {
  const scope = withScope(outer, constNames(nodes));
  const kept = meaningful(nodes);
  if (kept.length === 0) {
    return 'null';
  }
  const inner = `${indent}  `;
  if (kept.length === 1 && kept[0].type === 'element' && !kept[0].name.startsWith('svelte:')) {
    return `(\n${inner}${renderElement(kept[0], context, scope, inner, key ? [`key={${key}}`] : [])}\n${indent})`;
  }
  if (key) {
    context.fragment = true;
  }
  const open = key ? `<Fragment key={${key}}>` : '<>';
  const close = key ? '</Fragment>' : '</>';
  return `(\n${inner}${open}\n${renderChildren(nodes, context, scope, `${inner}  `).block}\n${inner}${close}\n${indent})`;
}

function listExpression(list, context, scope) {
  const code = rewriteExpression(list, context, scope);
  if (code.startsWith('{')) {
    return `Array.from(${code})`;
  }
  return /^[\w$.?]+(\[[^\]]*\]|\([^()]*\))*$/.test(code) ? code : `(${code})`;
}

function wrapTest(code) {
  return /\?|=>|(?<![=!<>])=(?!=)/.test(code) ? `(${code})` : code;
}

function renderBlock(node, context, scope, indent) {
  if (node.type === 'if') {
    const chain = node.branches.map(branch => `${wrapTest(rewriteExpression(branch.test.trim(), context, scope))} ? ${renderBranch(branch.children, context, scope, indent)}`);
    const tail = node.otherwise ? renderBranch(node.otherwise, context, scope, indent) : 'null';
    return `{${chain.join(' : ')} : ${tail}}`;
  }
  if (node.type === 'each') {
    let index = node.index;
    if (!index) {
      index = 'index';
      for (let count = 2; scope.has(index); count++) {
        index = `index${count}`;
      }
    }
    const inner = withScope(scope, [...declared(node.pattern), ...declared(index)]);
    const key = node.key ? rewriteExpression(node.key, context, inner) : index;
    const parameters = node.key && !node.index ? node.pattern : `${node.pattern}, ${index}`;
    const list = listExpression(node.list, context, scope);
    const body = `${list}.map((${parameters}) => ${renderBranch(node.children, context, inner, indent, key)})`;
    if (node.otherwise) {
      return `{${list}.length === 0 ? ${renderBranch(node.otherwise, context, scope, indent)} : ${body}}`;
    }
    return `{${body}}`;
  }
  if (node.type === 'await') {
    const lines = [comment(`TODO port: {#await ${node.expr.trim()}}: load it into ViewModel state and branch on it; the branches follow`)];
    const branches = [
      [node.pending, scope],
      [node.then, withScope(scope, declared(node.thenVar))],
      [node.catch, withScope(scope, declared(node.catchVar))]
    ];
    for (const [children, branchScope] of branches) {
      if (children) {
        const branch = renderBranch(children, context, branchScope, indent);
        if (branch !== 'null') {
          lines.push(`{false && ${branch}}`);
        }
      }
    }
    return lines.join(`\n${indent}`);
  }
  if (node.type === 'key') {
    return `${comment(`TODO port: {#key ${node.head.trim()}} remounts its content when the value changes: put key={...} on the root`)}\n${renderChildren(node.children, context, scope, indent).block}`;
  }
  if (node.type === 'snippet') {
    const parameters = /\(([\s\S]*)\)\s*$/.exec(node.head)?.[1] ?? '';
    const inner = withScope(scope, declared(parameters));
    return `${comment(`TODO port: {#snippet ${node.head.trim()}} as a component or a function`)}\n${indent}{false && ${renderBranch(node.children, context, inner, indent)}}`;
  }
  return comment(`TODO port: {#${node.block} ${node.head ?? ''}}`);
}

function renderSpecialElement(node, context, scope, indent) {
  const original = `<${node.name} ${node.attributes.map(attribute => (attribute.spread !== undefined ? `{...${attribute.spread}}`
    : `${attribute.name}${attribute.none ? '' : `=${attribute.parts.map(part => part.text ?? `{${part.expr}}`).join('')}`}`)).join(' ')}>`;
  if (node.name === 'svelte:fragment') {
    return `<>\n${renderChildren(node.children, context, scope, `${indent}  `).block}\n${indent}</>`;
  }
  const note = comment(`TODO port: ${original}`);
  if (!node.children.length) {
    return note;
  }
  return `${note}\n${indent}{false && ${renderBranch(node.children, context, scope, indent)}}`;
}

function renderElement(node, context, scope, indent, extra = []) {
  if (node.name.startsWith('svelte:')) {
    return renderSpecialElement(node, context, scope, indent);
  }
  const component = /^[A-Z]/.test(node.name) || node.name.includes('.');
  if (component) {
    context.components.add(node.name.split('.')[0]);
  }
  const attributes = [...extra, ...renderAttributes(node, context, scope)];
  const children = node.children.length && !VOID.has(node.name) ? renderChildren(node.children, context, scope, `${indent}  `) : null;
  let open = `<${node.name}`;
  let line = `${indent}${open}`;
  for (const attribute of attributes) {
    if (!attribute.includes('\n') && line.length + attribute.length + 1 > 110 && line.trim() !== open) {
      open += `\n${indent}  ${attribute}`;
      line = `${indent}  ${attribute}`;
    } else {
      open += ` ${attribute}`;
      line += ` ${attribute}`;
    }
  }
  if (!children) {
    return `${open} />`;
  }
  if (children.inline !== null && (open.length + children.inline.length + node.name.length * 2 + 5) < 110 && !open.includes('\n')) {
    return `${open}>${children.inline}</${node.name}>`;
  }
  return `${open}>\n${children.block}\n${indent}</${node.name}>`;
}

// The children of an element, as one line when they are only text and
// expressions that fit, else as lines, each prefixed with `indent`.
function renderChildren(nodes, context, outer, indent) {
  const scope = withScope(outer, constNames(nodes));
  const items = [];
  nodes.forEach((node, position) => {
    if (node.type === 'text') {
      const value = node.value;
      if (!value.trim()) {
        items.push({ kind: 'ws', newline: value.includes('\n') });
        return;
      }
      items.push({
        kind: 'text',
        text: escapeText(value.trim().replace(/\s+/g, ' ')),
        lead: /^\s/.test(value) ? (/^\s*\n/.test(value) || /^[^\S\n]*\n/.test(value) ? 'newline' : 'space') : '',
        trail: /\s$/.test(value) ? (/\n\s*$/.test(value) ? 'newline' : 'space') : ''
      });
    } else if (node.type === 'comment') {
      if (!/^\s*svelte-ignore/.test(node.value)) {
        items.push({ kind: 'comment', text: comment(node.value) });
      }
    } else if (node.type === 'expr') {
      items.push({ kind: 'expr', text: `{${rewriteExpression(node.code.trim(), context, scope)}}` });
    } else if (node.type === 'html') {
      items.push({ kind: 'comment', text: comment('TODO port: check that this HTML is sanitized (it was {@html})') });
      items.push({ kind: 'element', text: `<span dangerouslySetInnerHTML={{ __html: ${rewriteExpression(node.code.trim(), context, scope)} }} />` });
    } else if (node.type === 'tag') {
      items.push({ kind: 'comment', text: comment(`TODO port: ${node.kind === 'stray' ? node.code : `{@${node.kind} ${node.code}}`}`) });
    } else if (node.type === 'element') {
      items.push({ kind: 'element', text: renderElement(node, context, scope, indent) });
    } else {
      items.push({ kind: 'expr', text: renderBlock(node, context, scope, indent), block: true });
    }
    void position;
  });

  // Whitespace between inline neighbours is a space in HTML: keep it.
  const inlineKind = item => item && !item.block && (item.kind === 'text' || item.kind === 'expr');
  const expanded = [];
  items.forEach((item, position) => {
    const before = items.slice(0, position).reverse().find(other => other.kind !== 'ws');
    const after = items.slice(position + 1).find(other => other.kind !== 'ws');
    if (item.kind === 'ws') {
      const between = before && after && !(before.kind === 'comment' || after.kind === 'comment');
      if (between && (!item.newline || (inlineKind(before) && inlineKind(after)))) {
        expanded.push({ kind: 'space' });
      }
    } else if (item.kind === 'text') {
      const sibling = items[position - 1];
      if (item.lead && before && (item.lead === 'space' || inlineKind(before)) && sibling?.kind !== 'ws') {
        expanded.push({ kind: 'space' });
      }
      expanded.push(item);
      const following = items[position + 1];
      if (item.trail && after && (item.trail === 'space' || inlineKind(after)) && following?.kind !== 'ws') {
        expanded.push({ kind: 'space' });
      }
    } else {
      expanded.push(item);
    }
  });

  let inline = null;
  if (expanded.length && expanded.every(item => ['text', 'expr', 'space', 'element'].includes(item.kind) && !item.text?.includes('\n') && !item.block)
    && expanded.filter(item => item.kind === 'element').length <= 1) {
    const joined = expanded.map(item => (item.kind === 'space' ? ' ' : item.text)).join('').trim();
    if (joined.length + indent.length <= 100 && joined) {
      inline = joined;
    }
  }
  const lines = expanded.map(item => (item.kind === 'space' ? `${indent}{' '}` : `${indent}${item.text}`));
  return { inline, block: lines.join('\n') };
}

// markup: the Svelte template without its <script> and <style>.
// names: script names read as `vm.<name>`; states: those with a setter.
// Returns the JSX of the screen (indented by 4) and what it needs.
export function convertMarkup(markup, { names = new Set(), states = new Set() } = {}) {
  const context = { names, states, fragment: false, components: new Set() };
  const nodes = parseMarkup(markup);
  const kept = meaningful(nodes);
  const rendered = (kept.length === 1 && kept[0].type === 'element' && !kept[0].name.startsWith('svelte:'))
    ? renderElement(kept[0], context, new Set(), '    ')
    : `<>\n${renderChildren(nodes, context, new Set(), '      ').block}\n    </>`;
  return {
    jsx: `    ${rendered}`,
    fragment: context.fragment,
    components: [...context.components],
    todos: (rendered.match(/TODO port/g) ?? []).length
  };
}
