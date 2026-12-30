// The values of a JSON text that a person can change one by one, each with its place in the text, so that changing one leaves
// every other character as it was: « 4990.00 » or a number of twenty digits would not survive a JSON.parse then a JSON.stringify.

// A string, a number, true, false or null: where it stands (« lines[0].sku ») and its characters in the text.
export type JsonScalar = { path: string; start: number; end: number };

type Open = { path: string; list: boolean; index: number; key: string | null };

const TOKENS = /"[^"\\]*(?:\\.[^"\\]*)*"|[^\s,:[\]{}"]+|[,:[\]{}]/g;

const placeIn = (open: Open | undefined): string => {
  if (!open) {
    return '';
  }
  if (open.list) {
    return `${open.path}[${open.index}]`;
  }
  return open.path ? `${open.path}.${open.key}` : `${open.key}`;
};

export const isJsonText = (text: string): boolean => {
  try {
    JSON.parse(text);
    return true;
  } catch {
    return false;
  }
};

// The scalars of the text, in its order; none for a text that is not JSON.
export function jsonScalars(text: string): JsonScalar[] | null {
  if (!isJsonText(text)) {
    return null;
  }
  const scalars: JsonScalar[] = [];
  const opened: Open[] = [];
  for (const { 0: token, index: start } of text.matchAll(TOKENS)) {
    const inside = opened.at(-1);
    if (token === '{' || token === '[') {
      opened.push({ path: placeIn(inside), list: token === '[', index: 0, key: null });
    } else if (token === '}' || token === ']') {
      opened.pop();
    } else if (token === ',' && inside) {
      inside.index++;
      inside.key = null;
    } else if (token !== ':') {
      if (inside && !inside.list && inside.key === null) {
        inside.key = JSON.parse(token) as string;
      } else {
        scalars.push({ path: placeIn(inside), start, end: start + token.length });
      }
    }
  }
  return scalars;
}

// The text with one member or one item a line, each value left as it is written; a text that is not JSON as it was.
export function indentedJson(text: string): string {
  if (!isJsonText(text)) {
    return text;
  }
  let depth = 0;
  let previous = '';
  let indented = '';
  const line = () => `\n${'  '.repeat(depth)}`;
  for (const [token] of text.matchAll(TOKENS)) {
    const opened = previous === '{' || previous === '[';
    if (token === '}' || token === ']') {
      depth--;
      indented += opened ? token : line() + token;
    } else {
      indented += (opened || previous === ',' ? line() : '') + (token === ':' ? ': ' : token);
    }
    if (token === '{' || token === '[') {
      depth++;
    }
    previous = token;
  }
  return indented;
}
