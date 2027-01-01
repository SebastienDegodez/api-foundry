// How the portal writes one change of the schema of a GraphQL API, the same on the « Changements » page, in the migration guides and
// in the catalogue (Foundry.Application's GraphQlChangeWords writes the same in Markdown): the field or the argument, then what changes
// of it, « champ rating retiré », « argument first de similar devient obligatoire ».
import type { ApiChange, SchemaElement } from './foundry';
import { labelOf, type Labels } from './labels';
import { groupedText } from './written';

const SEPARATOR = ' · ';
const ARGUMENTS = '()';
const MARKER = '[oneOf]';

// Whether this change is one of a GraphQL schema; the operation itself, removed or added, is written as that of a REST API.
export const isOfASchema = (change: ApiChange) => change.kind === 'deprecated' || change.part === 'input' || change.part === 'output';

// Whether this key is that of an operation or of a type of a GraphQL API: « QUERY film », « TYPE Film ».
export const isOfGraphQl = (key: string) => /^(QUERY|MUTATION|SUBSCRIPTION|TYPE) /.test(key);

const worded = (labels: Labels, key: string, ...parameters: unknown[]) => labelOf(labels, `ui.changes.graphql.${key}`, ...parameters);

// « champ rating », « argument first de similar », « valeur DRAMA », « résultat », « opération »: the items of a list are written
// right after its name, « similar[] ».
function whatText(labels: Labels, { kind, part, location, value }: ApiChange): string {
  const [first] = location;
  const argument = location.indexOf(ARGUMENTS);
  if (kind === 'deprecated' && value !== '') {
    return worded(labels, 'value', value);
  }
  if (part === '') {
    return worded(labels, 'operation');
  }
  if (argument >= 0) {
    return worded(labels, argument === 0 ? 'argument' : 'argumentOf', location.slice(argument + 1).join(''), first);
  }
  if (first === undefined || first === MARKER) {
    return worded(labels, 'result');
  }
  return first === '[]' ? worded(labels, 'items') : worded(labels, 'field', location.join(''));
}

// By the verdict of diff.classifier v1 when there are words for it, else by whether the client sends or reads the value.
export function schemaChangeText(labels: Labels, change: ApiChange): string {
  const key = `${change.kind}.${change.sign}`;
  const side = change.part === 'input' || change.location.includes(ARGUMENTS) ? 'input' : 'output';
  const words = [`${key}.${change.verdict}`, `${key}.${side}`].find(candidate => `ui.changes.graphql.${candidate}` in labels) ?? key;
  const value = change.kind === 'nature' ? worded(labels, `nature.${change.value}`) : change.value;
  return worded(labels, words, whatText(labels, change), value);
}

// « requête », « type · utilisé par QUERY film, QUERY search, et 3 autres opérations »; « message · utilisé par CreateRefund » for a gRPC service.
export function elementText(labels: Labels, element: SchemaElement, protocol: 'graphql' | 'grpc' = 'graphql'): string {
  const kind = labelOf(labels, `ui.changes.${protocol}.kind.${element.kind}`);
  if (element.calls.length === 0) {
    return kind;
  }
  const others = element.otherCalls > 0 ? [worded(labels, `others.${element.otherCalls === 1 ? 'one' : 'many'}`, groupedText(element.otherCalls))] : [];
  return kind + SEPARATOR + worded(labels, 'usedBy', [...element.calls, ...others].join(', '));
}
