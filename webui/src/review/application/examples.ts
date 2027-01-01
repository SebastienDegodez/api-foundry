import { isMap, isScalar, isSeq, parseDocument, Scalar, type YAMLMap } from 'yaml';

// The example of one item, as zone 4 of the Review screen previews it: its
// request and response, or the message of an events API, in the APIExamples file that holds it
// (operations.<VERB /path>.<item name>, the name alone of a query or of a mutation
// of GraphQL or of a method of gRPC), written as JSON. A number keeps the
// digits the file holds (0.10 stays 0.10, as a person corrected it). Null when
// no file holds it.
type Files = { path?: string; content: string }[];
type Doc = ReturnType<typeof parseDocument>;

// The example of one item as zone 4 sums it up.
export type ExampleSummary = {
  call: string;
  requestBody: string | null;
  answer: string | null;
  status: string;
  responseBody: string | null;
  full: string;
};
type Keyed = { operation: string; itemName: string };

// Microcks attaches the examples of QUERY film to the name of its field; QUERY /films, a call of REST, is kept whole.
const place = ({ operation, itemName }: Keyed) => ['operations', operation.replace(/^(?:QUERY|MUTATION) (?=[_A-Za-z]\w*$)/, ''), itemName];

export function exampleOf(files: Files, item: Keyed): string | null {
  for (const file of files) {
    const example = readExamples(file.content)?.getIn(place(item), true);
    if (example !== undefined) {
      return json(example, '');
    }
  }
  return null;
}

// The example of one item as zone 4 sums it up, like the mock-up: the call
// with its path parameters in place (PATCH /pastry/Eclair) and its request
// body, then the answer (→ 200 application/json) and its body; the whole
// example stays at hand as JSON. Null when no file holds it.
export function exampleSummary(files: Files, item: Keyed): ExampleSummary | null {
  for (const file of files) {
    const example = readExamples(file.content)?.getIn(place(item), true);
    if (example !== undefined) {
      return summary(example, item.operation);
    }
  }
  return null;
}

// The summaries of many items, each file read once: by item key
// (<operation> <item name>).
export function exampleSummaries(files: Files, items: Keyed[]): Map<string, ExampleSummary | null> {
  const documents = files.map(file => readExamples(file.content)).filter((document): document is Doc => document !== null);
  return new Map(items.map(item => {
    const example = documents.map(document => document.getIn(place(item), true))
      .find(found => found !== undefined);
    return [`${item.operation} ${item.itemName}`, example === undefined ? null : summary(example, item.operation)] as const;
  }));
}

// The summary of an item's example with the values a person is typing in
// place of the ones it holds (E5.5): zone 4 follows the editor keystroke by
// keystroke. Each edit is read as the correction will be written: JSON, or
// text when it is not JSON; an emptied value is left out. Null when no file
// holds the example.
export function editedSummary(files: Files, item: Keyed, edits: Record<string, string>): ExampleSummary | null {
  for (const file of files) {
    const document = readExamples(file.content);
    const held = place(item);
    if (document?.getIn(held, true) !== undefined) {
      Object.entries(edits).forEach(([path, text]) => edit(document, [...held, ...segments(path)], text));
      return summary(document.getIn(held, true), item.operation);
    }
  }
  return null;
}

// The names and indexes of a path: request.body.tags[0] → request, body, tags, 0.
export function segments(path: string): (string | number)[] {
  return [...path.matchAll(/([^.[\]]+)|\[(\d+)]/g)].map(found => (found[1] ?? Number(found[2])));
}

const typed = new WeakMap<object, string>();

function edit(document: Doc, path: (string | number)[], text: string) {
  if (text.trim() === '') {
    document.deleteIn(path);
    return;
  }
  const value = parsed(text);
  const node = value !== null && typeof value === 'object' ? document.createNode(value) : new Scalar(value);
  typed.set(node, text.trim());
  document.setIn(path, node);
}

function parsed(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch (notJson) {
    return text;
  }
}

// A message has neither call nor answer: its headers, one a line, then its content.
function message(sent: YAMLMap, operation: string): ExampleSummary {
  const headers = sent.get('headers', true);
  const payload = sent.get('payload', true);
  return {
    call: operation,
    requestBody: isMap(headers) && headers.items.length > 0 ? headers.items.map(({ key, value }) => `${scalar(key)}: ${scalar(value)}`).join('\n') : null,
    answer: null,
    status: '',
    responseBody: payload === undefined ? null : json(payload, ''),
    full: ''
  };
}

function summary(example: unknown, operation: string): ExampleSummary {
  const at = (...path: string[]) => (isMap(example) ? example.getIn(path, true) : undefined);
  const sent = at('eventMessage');
  if (isMap(sent)) {
    return { ...message(sent, operation), full: json(example, '') };
  }
  const parameters = at('request', 'parameters');
  const call = operation.replace(/\{([^{}]+)}/g, (whole: string, name: string) => {
    const value = isMap(parameters) ? parameters.get(name) : undefined;
    return value === undefined || value === null ? whole : encodeURIComponent(String(value));
  });
  const status = at('response', 'status');
  const mediaType = at('response', 'mediaType');
  const answer = ['→', scalar(status), scalar(mediaType)].filter(Boolean).join(' ');
  return {
    call,
    requestBody: at('request', 'body') === undefined ? null : json(at('request', 'body'), ''),
    answer: answer === '→' ? null : answer,
    status: scalar(status),
    responseBody: at('response', 'body') === undefined ? null : json(at('response', 'body'), ''),
    full: json(example, '')
  };
}

function scalar(node: unknown): string {
  return isScalar(node) && node.value !== null && node.value !== undefined ? String(node.value) : '';
}

function readExamples(content: string): Doc | null {
  try {
    const document = parseDocument(content, { keepSourceTokens: true });
    return document.errors.length === 0 ? document : null;
  } catch (unreadable) {
    return null;
  }
}

const JSON_NUMBER = /^-?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?$/;

function json(node: any, indent: string): string {
  const inner = `${indent}  `;
  if (isMap(node)) {
    const members = node.items.map((pair: any): string => `${inner}${JSON.stringify(String(key(pair.key)))}: ${json(pair.value, inner)}`);
    return members.length === 0 ? '{}' : `{\n${members.join(',\n')}\n${indent}}`;
  }
  if (isSeq(node)) {
    const members = node.items.map((member: any): string => `${inner}${json(member, inner)}`);
    return members.length === 0 ? '[]' : `[\n${members.join(',\n')}\n${indent}]`;
  }
  const source = typed.get(node) ?? node?.srcToken?.source ?? '';
  if (isScalar(node) && typeof node.value === 'number' && JSON_NUMBER.test(source)) {
    return source;
  }
  return JSON.stringify(isScalar(node) ? node.value : (node ?? null)) ?? 'null';
}

function key(node: unknown): unknown {
  return isScalar(node) ? node.value : node;
}
