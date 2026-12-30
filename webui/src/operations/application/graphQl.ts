// The operations of a GraphQL API as the person reads them (FR-101, FR-103, FR-105): its queries and its modifications in two groups,
// then one of them, what they send and what they receive in the words of the page of a REST operation, and the call to copy. A type
// that comes back to itself stops at its name: the person chooses the type to read. What Foundry could not read is said, and no field
// stands in its place.
import type { AnswerRow } from '../../shared/kernel/answers';
import type { GraphQlField, GraphQlFields, GraphQlOperationPage, GraphQlOperations, GraphQlTypes } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { CopiedText } from './copiedText';
import { callNoteKey, graphQlMockView } from './graphQlMock';
import type { MockExamplesView } from './mockExamples';
import { verbAndPath } from './operations';

export type OperationLine = { operation: string; name: string; description: string | null; deprecated: boolean };
export type OperationsView = {
  // Why no description is shown; none when Foundry read the schema.
  note: string | null;
  groups: { key: string; title: string; lines: OperationLine[] }[];
  // The names of the subscriptions; none when the schema declares none.
  subscriptions: string[];
};
// The fields of a type or the arguments of an operation, and how many are not shown; none when all are.
export type FieldsView = { rows: AnswerRow[]; leftOut: string | null };
export type TypeView = { key: string; name: string; description: string | null; fields: FieldsView };
export type TypesView = { choices: TypeView[]; leftOut: string | null };
export type OperationView = {
  // What stands for the operation when Foundry could not read it.
  note: string | null;
  description: string | null;
  // « Déprécié : … », why it is deprecated; none unless it is.
  deprecated: string | null;
  sent: FieldsView;
  inputs: TypesView;
  // Its type as the schema writes it, whether it may be null, and what it stands for.
  result: { type: string; facts: string[] };
  types: TypesView;
  // The query, its variables and the command, in this order; none when an example would be too large or too deep.
  call: CopiedText[];
  callNote: string;
  // None when Foundry read neither the operation nor its examples.
  mock: MockExamplesView | null;
};

const NOTHING: Pick<OperationView, 'sent' | 'inputs' | 'types'> = {
  sent: { rows: [], leftOut: null }, inputs: { choices: [], leftOut: null }, types: { choices: [], leftOut: null }
};

const leftOut = (label: Label, count: number) => (count > 0 ? label('ui.graphql.leftOut', count) : null);
const nullText = (label: Label, field: GraphQlField) => label(field.nullable ? 'ui.graphql.nullable' : 'ui.graphql.required');

function deprecationText(label: Label, reason: string | null): string | null {
  if (reason === null) {
    return null;
  }
  return reason ? label('ui.graphql.deprecation.reason', reason) : label('ui.operations.meaning.deprecated');
}

// What its type stands for: what the schema says of it, the values of an enumeration, then the meaning of each the schema describes, one a line,
// or the types of a union or of an interface.
function standsFor(label: Label, { type, typeDescription, values, oneOf }: GraphQlField): string[] {
  const written = values.map(({ value, deprecated }) => (deprecated ? label('ui.graphql.value.deprecated', value) : value));
  const meanings = values.flatMap(({ value, description }) => (description === null ? [] : [label('ui.graphql.meaning', value, description)]));
  return [
    ...(typeDescription === null ? [] : [label('ui.graphql.meaning', type.replace(/[[\]!]/g, ''), typeDescription)]),
    ...(written.length > 0 ? [label('ui.graphql.values', written.join(', '))] : []),
    ...(meanings.length > 0 ? [meanings.join('\n')] : []),
    ...(oneOf.length > 0 ? [label('ui.graphql.oneOf', oneOf.join(', '))] : [])
  ];
}

function row(label: Label, field: GraphQlField): AnswerRow {
  return {
    name: field.name,
    type: field.type,
    rule: nullText(label, field),
    meaning: {
      deprecated: field.deprecation === null ? null : label('ui.operations.meaning.deprecated'),
      description: field.description,
      values: [
        ...(field.deprecation ? [label('ui.graphql.deprecation.reason', field.deprecation)] : []),
        ...(field.default === null ? [] : [label('ui.operations.meaning.default', field.default)]),
        ...standsFor(label, field),
        ...(field.arguments.length > 0 ? [label('ui.graphql.arguments', field.arguments.join(', '))] : [])
      ]
    }
  };
}

const fieldsView = (label: Label, fields: GraphQlFields): FieldsView => ({ rows: fields.shown.map(field => row(label, field)), leftOut: leftOut(label, fields.leftOut) });

const typesView = (label: Label, types: GraphQlTypes): TypesView => ({
  choices: types.choices.map(type => ({ key: type.name, name: type.name, description: type.description, fields: fieldsView(label, type.fields) })),
  leftOut: leftOut(label, types.leftOut)
});

type Call = NonNullable<GraphQlOperationPage['detail']>['call'];

function callOf(label: Label, call: Call): CopiedText[] {
  const text = (key: string, written: string): CopiedText => ({ key, title: label(`ui.graphql.call.${key}`), copy: label(`ui.graphql.call.copy.${key}`), text: written });
  return call ? [text('query', call.query), text('variables', call.variables), ...(call.curl ? [text('curl', call.curl)] : [])] : [];
}

export function graphQlOperationsView(label: Label, page: GraphQlOperations): OperationsView {
  const lines = page.operations.map(({ operation, description, deprecated }) => ({ operation, ...verbAndPath(operation), description, deprecated }));
  const group = (key: string, verb: string) => ({
    key, title: label(`ui.graphql.${key}`), lines: lines.filter(line => line.verb === verb).map(({ operation, path, description, deprecated }) => ({ operation, name: path, description, deprecated }))
  });
  return {
    note: page.reading === 'read' ? null : label(`ui.graphql.reading.${page.reading}`),
    groups: [group('queries', 'QUERY'), group('mutations', 'MUTATION')].filter(one => one.lines.length > 0),
    subscriptions: page.subscriptions
  };
}

export function graphQlOperationView(label: Label, { reading, detail, mock }: GraphQlOperationPage): OperationView {
  if (!detail) {
    return { note: label(`ui.graphql.reading.${reading}`), description: null, deprecated: null, ...NOTHING, result: { type: '', facts: [] }, call: [], callNote: '', mock: mock && graphQlMockView(label, mock) };
  }
  const { result, call } = detail;
  return {
    note: null,
    description: result.description,
    deprecated: deprecationText(label, result.deprecation),
    sent: fieldsView(label, detail.arguments),
    inputs: typesView(label, detail.inputs),
    result: { type: result.type, facts: [nullText(label, result), ...standsFor(label, result)] },
    types: typesView(label, detail.types),
    call: callOf(label, call),
    callNote: label(call ? callNoteKey(mock) : 'ui.graphql.call.none'),
    mock: graphQlMockView(label, mock)
  };
}
