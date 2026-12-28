// The values a person changes in the request of a reviewed example before trying it (P1.5), as pure functions: those of its path, of
// its query string and of its body, never its headers nor its verb; what they send of them; and what the contract says of a value
// it does not expect, which never stops the trial. The address of the mock is no value.
import { valueRules } from '../../shared/kernel/fields';
import type { ExampleRequest, FieldRules, OperationField, TrialChanges } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { isJsonText, jsonScalars, type JsonScalar } from './jsonScalars';

export type TrialPlace = 'path' | 'query' | 'body';

// A value of the request, as a person reads it, with what the contract says of it when it says something. One the contract declares
// in the query string and the example leaves out is « absent » until it is written.
export type TrialField = {
  id: string;
  place: TrialPlace;
  name: string;
  written: string;
  kind: string | null;
  required: boolean;
  rules: FieldRules | null;
  absent?: boolean;
  // Where it stands in the body; none for the whole body, written as one text.
  scalar?: JsonScalar;
};

// What the person wrote, by the id of the field.
export type TrialEdits = Record<string, string>;

// Beyond this many values, the body is one text to edit: a list nobody reads would hide it.
const MOST_FIELDS = 60;
const NUMBER = /^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?$/;
const INTEGER = /^-?\d+$/;
const LONE_SURROGATE = /\p{Surrogate}/gu;
const LITERAL = /^(?:true|false|null)$/;

// A value escaped as Foundry sends it, which escapes more than encodeURIComponent and replaces half a character.
const escaped = (value: string): string => encodeURIComponent(value.replace(LONE_SURROGATE, '\ufffd'))
  .replace(/[!'()*]/g, character => `%${character.charCodeAt(0).toString(16).toUpperCase()}`);

const decoded = (written: string): string => {
  try {
    return decodeURIComponent(written);
  } catch {
    return written;
  }
};

const said = (field: OperationField | undefined) =>
  ({ kind: field?.type.kind ?? null, required: field?.required ?? false, rules: field?.rules ?? null });

// A segment of the path that holds one parameter, « v{version} »: what stands around it, and its name.
const parameterOf = (segment: string) => /^([^{}]*)\{([^{}]+)\}([^{}]*)$/.exec(segment);
const segmentsOf = (key: string) => key.slice(key.indexOf(' ') + 1).split('/');

function pathFields(key: string, request: ExampleRequest, fields: OperationField[]): TrialField[] {
  const written = request.path.split('/');
  const segments = segmentsOf(key);
  if (segments.length !== written.length) {
    return [];
  }
  return segments.flatMap((segment, index) => {
    const [, before = '', name, after = ''] = parameterOf(segment) ?? [];
    const value = written[index] ?? '';
    return name === undefined ? [] : [{
      id: `path:${name}`, place: 'path' as const, name, written: decoded(value.slice(before.length, value.length - after.length)),
      ...said(fields.find(field => field.place === 'path' && field.name === name)), required: true
    }];
  });
}

function queryFields(request: ExampleRequest, fields: OperationField[]): TrialField[] {
  const declared = fields.filter(field => field.place === 'query');
  const given = [...new URLSearchParams(request.query)];
  const absent = declared.filter(field => !given.some(([name]) => name === field.name));
  return [
    ...given.map(([name, written], index) => ({ id: `query:${index}`, place: 'query' as const, name, written, ...said(declared.find(field => field.name === name)) })),
    ...absent.map(field => ({ id: `query:${field.name}`, place: 'query' as const, name: field.name, written: '', ...said(field), absent: true }))
  ];
}

// What the contract says of a value of the body: of « tags[2] », what it says of the items of « tags ».
function saidInBody(path: string, fields: OperationField[]) {
  const name = path.replace(/\[\d+\]/g, '[]');
  const named = (wanted: string) => fields.find(field => field.place === 'body' && field.name === wanted);
  const list = name.endsWith('[]') ? named(name.slice(0, -2)) : undefined;
  return list ? { kind: list.type.items, required: false, rules: null } : said(named(name));
}

const valueOf = (token: string): string => (token.startsWith('"') ? JSON.parse(token) as string : token);

function bodyFields(request: ExampleRequest, fields: OperationField[]): TrialField[] {
  if (!request.body) {
    return [];
  }
  const scalars = jsonScalars(request.body);
  if (!scalars || scalars.length === 0 || scalars.length > MOST_FIELDS || scalars[0]!.path === '') {
    return [{ id: 'body', place: 'body', name: '', written: request.body, kind: null, required: false, rules: null }];
  }
  return scalars.map((scalar, index) => ({
    id: `body:${index}`, place: 'body', name: scalar.path, written: valueOf(request.body.slice(scalar.start, scalar.end)), scalar, ...saidInBody(scalar.path, fields)
  }));
}

// The values of the request of an example, in the order it is read: its path, its query string, its body.
export const trialFields = (key: string, request: ExampleRequest, fields: OperationField[]): TrialField[] =>
  [...pathFields(key, request, fields), ...queryFields(request, fields), ...bodyFields(request, fields)];

export const valueIn = (edits: TrialEdits, field: TrialField): string => edits[field.id] ?? field.written;
const isChanged = (edits: TrialEdits, field: TrialField): boolean => valueIn(edits, field) !== field.written;

// The value as the body writes it: between quotes when the contract, or else the example, has a string there; else as it is when it is a
// number, true, false or null; else between quotes, for the mock to refuse it.
function jsonOf(field: TrialField, value: string, token: string): string {
  const isString = field.kind ? field.kind === 'string' : token.startsWith('"');
  const bare = value.trim();
  return !isString && (NUMBER.test(bare) || LITERAL.test(bare)) ? bare : JSON.stringify(value);
}

function bodyWith(body: string, fields: TrialField[], edits: TrialEdits): string {
  return fields.reduceRight((text, field) => {
    const { scalar } = field;
    const value = valueIn(edits, field);
    return scalar ? text.slice(0, scalar.start) + jsonOf(field, value, body.slice(scalar.start, scalar.end)) + text.slice(scalar.end) : value;
  }, body);
}

// What the person changed, to send with the example; none when nothing did. A parameter of the query string whose value was cleared is
// not sent.
export function changesOf(request: ExampleRequest, fields: TrialField[], edits: TrialEdits): TrialChanges | null {
  const changed = fields.filter(field => isChanged(edits, field));
  const at = (place: TrialPlace) => changed.filter(field => field.place === place);
  if (changed.length === 0) {
    return null;
  }
  const query = fields.filter(field => field.place === 'query' && (isChanged(edits, field) ? valueIn(edits, field) !== '' : !field.absent));
  return {
    ...(at('path').length > 0 ? { path: Object.fromEntries(at('path').map(field => [field.name, valueIn(edits, field)])) } : {}),
    ...(at('query').length > 0 ? { query: query.map(field => ({ name: field.name, value: valueIn(edits, field) })) } : {}),
    ...(at('body').length > 0 ? { body: bodyWith(request.body, at('body'), edits) } : {})
  };
}

// The request as it leaves for the mock, with what the person changed.
export function requestWith(key: string, request: ExampleRequest, changes: TrialChanges | null): ExampleRequest {
  const written = request.path.split('/');
  const path = segmentsOf(key).map((segment, index) => {
    const [, before = '', name = '', after = ''] = parameterOf(segment) ?? [];
    const value = changes?.path?.[name];
    return value === undefined ? written[index] ?? '' : before + escaped(value) + after;
  });
  const body = changes?.body ?? request.body;
  return {
    ...request,
    // Without a body, nothing says its type.
    headers: body ? request.headers : Object.fromEntries(Object.entries(request.headers).filter(([name]) => !/^content-/i.test(name))),
    path: changes?.path ? path.join('/') : request.path,
    query: changes?.query ? changes.query.map(({ name, value }) => `${escaped(name)}=${escaped(value)}`).join('&') : request.query,
    body
  };
}

const isOfKind = (kind: string, value: string): boolean => {
  switch (kind) {
    case 'integer': return NUMBER.test(value) && Number.isInteger(Number(value));
    case 'number': return NUMBER.test(value);
    case 'boolean': return value === 'true' || value === 'false';
    default: return true;
  }
};

// Which of two numbers comes first; two integers to the last digit.
const compared = (left: string, right: string): number =>
  (INTEGER.test(left) && INTEGER.test(right) ? Number(BigInt(left) - BigInt(right)) : Number(left) - Number(right));

function keepsRules(rules: FieldRules, kind: string | null, value: string): boolean {
  const isNumber = kind === 'integer' || kind === 'number';
  const { minimum, maximum, minLength, maxLength } = rules;
  const length = [...value].length;
  return (rules.values.length === 0 || rules.values.includes(value))
    && (!isNumber || !minimum || (minimum.exclusive ? compared(value, minimum.value) > 0 : compared(value, minimum.value) >= 0))
    && (!isNumber || !maximum || (maximum.exclusive ? compared(value, maximum.value) < 0 : compared(value, maximum.value) <= 0))
    && (isNumber || (length >= (minLength ?? 0) && length <= (maxLength ?? length)));
}

// What the contract expects in place of a value the person changed (« amount : un nombre entier est attendu »); none for a value it
// takes, one it says nothing of, or one of the example, which was reviewed. A pattern is not checked: the page would run it; nor are a
// format, the rules of the items of a list, nor whether null is allowed, which the page does not know.
export function departureOf(label: Label, field: TrialField, edits: TrialEdits): string | null {
  if (!isChanged(edits, field)) {
    return null;
  }
  const value = valueIn(edits, field);
  if (field.place === 'body' && !field.scalar) {
    return isJsonText(field.written) && !isJsonText(value) ? label('ui.operations.try.expected.json', label('ui.operations.try.wholeBody')) : null;
  }
  if (field.place !== 'body' && value === '') {
    return field.required ? label('ui.operations.try.expected.required', field.name) : null;
  }
  // Only the body, written again as JSON, drops the spaces around a number.
  const isText = field.place !== 'body' || !field.kind || field.kind === 'string';
  const read = isText ? value : value.trim();
  if (field.kind && !isOfKind(field.kind, read)) {
    return label(`ui.operations.try.expected.${field.kind}`, field.name);
  }
  return field.rules && !keepsRules(field.rules, field.kind, read)
    ? label('ui.operations.try.expected.rule', field.name, valueRules(label, field.rules).join(label('ui.operations.separator')))
    : null;
}
