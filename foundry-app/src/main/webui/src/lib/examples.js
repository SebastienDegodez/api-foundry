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
