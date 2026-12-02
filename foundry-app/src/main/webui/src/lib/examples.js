import { isMap, isScalar, isSeq, parseDocument } from 'yaml';

// The example of one item, as zone 4 of the Review screen previews it: its
// request and response in the APIExamples file that holds it
// (operations.<VERB /path>.<item name>), written as JSON. A number keeps the
// digits the file holds (0.10 stays 0.10, as a person corrected it). Null when
// no file holds it.
export function exampleOf(files, item) {
  for (const file of files) {
    const example = readExamples(file.content)?.getIn(['operations', item.operation, item.itemName], true);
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
export function exampleSummary(files, item) {
  for (const file of files) {
    const example = readExamples(file.content)?.getIn(['operations', item.operation, item.itemName], true);
    if (example !== undefined) {
      return summary(example, item.operation);
    }
  }
  return null;
}

// The summaries of many items, each file read once: by item key
// (<operation> <item name>).
export function exampleSummaries(files, items) {
  const documents = files.map(file => readExamples(file.content)).filter(Boolean);
  return new Map(items.map(item => {
    const example = documents.map(document => document.getIn(['operations', item.operation, item.itemName], true))
      .find(found => found !== undefined);
    return [`${item.operation} ${item.itemName}`, example === undefined ? null : summary(example, item.operation)];
  }));
}

function summary(example, operation) {
  const at = (...path) => (isMap(example) ? example.getIn(path, true) : undefined);
  const parameters = at('request', 'parameters');
  const call = operation.replace(/\{([^}]+)}/g, (whole, name) => {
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

function scalar(node) {
  return isScalar(node) && node.value !== null && node.value !== undefined ? String(node.value) : '';
}

function readExamples(content) {
  try {
    const document = parseDocument(content, { keepSourceTokens: true });
    return document.errors.length === 0 ? document : null;
  } catch (unreadable) {
    return null;
  }
}

const JSON_NUMBER = /^-?(0|[1-9]\d*)(\.\d+)?([eE][+-]?\d+)?$/;

function json(node, indent) {
  const inner = `${indent}  `;
  if (isMap(node)) {
    const members = node.items.map(pair => `${inner}${JSON.stringify(String(key(pair.key)))}: ${json(pair.value, inner)}`);
    return members.length === 0 ? '{}' : `{\n${members.join(',\n')}\n${indent}}`;
  }
  if (isSeq(node)) {
    const members = node.items.map(member => `${inner}${json(member, inner)}`);
    return members.length === 0 ? '[]' : `[\n${members.join(',\n')}\n${indent}]`;
  }
  if (isScalar(node) && typeof node.value === 'number' && JSON_NUMBER.test(node.srcToken?.source ?? '')) {
    return node.srcToken.source;
  }
  return JSON.stringify(isScalar(node) ? node.value : (node ?? null)) ?? 'null';
}

function key(node) {
  return isScalar(node) ? node.value : node;
}
